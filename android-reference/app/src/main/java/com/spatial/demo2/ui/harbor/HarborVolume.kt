package com.spatial.demo2.ui.harbor

import android.util.Log
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.pico.spatial.core.container.SpatialViewContent
import com.pico.spatial.core.ecs.CollisionComponent
import com.pico.spatial.core.ecs.DirectionalLightComponent
import com.pico.spatial.core.ecs.Entity
import com.pico.spatial.core.ecs.InteractableComponent
import com.pico.spatial.core.ecs.LoadType
import com.pico.spatial.core.ecs.ModelEntity
import com.pico.spatial.core.ecs.ObjectAudioComponent
import com.pico.spatial.core.ecs.TransformComponent
import com.pico.spatial.core.ecs.audio.AudioPlayerController
import com.pico.spatial.core.ecs.resource.AudioResource
import com.pico.spatial.core.ecs.resource.Material
import com.pico.spatial.core.ecs.resource.MeshResource
import com.pico.spatial.core.ecs.resource.PhysicallyBasedMaterial
import com.pico.spatial.core.ecs.resource.PhysicsMaterialResource
import com.pico.spatial.core.ecs.resource.ShapeResource
import com.pico.spatial.core.math.Color4
import com.pico.spatial.core.math.Vector3
import com.pico.spatial.ui.design.PicoTheme
import com.pico.spatial.ui.design.Text
import com.pico.spatial.ui.foundation.content.SpatialView
import com.pico.spatial.ui.foundation.gesture.TargetEntity
import com.pico.spatial.ui.foundation.gesture.detectSpatialTapGesture
import com.spatial.demo2.domain.model.EnemyKind
import com.spatial.demo2.domain.model.HarborEnemy
import com.spatial.demo2.domain.model.HarborState
import com.spatial.demo2.domain.model.RoundPhase
import com.spatial.demo2.ui.harbor.HarborViewModel
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlin.math.sin

@Composable
fun HarborVolume(store: HarborViewModel, motionFrame: Long, modifier: Modifier = Modifier) {
    val context = LocalContext.current
    val owner = remember { HarborSceneOwner() }
    var scene by remember { mutableStateOf<HarborScene?>(null) }
    var loadError by remember { mutableStateOf<String?>(null) }

    DisposableEffect(Unit) {
        onDispose {
            owner.disposed = true
            owner.scene?.close()
            owner.scene = null
            scene = null
        }
    }

    Box(modifier) {
        SpatialView(
            modifier = Modifier.fillMaxSize().pointerInput(scene) {
                val current = scene ?: return@pointerInput
                detectSpatialTapGesture(context, TargetEntity.any { current.targetFor(it) != null }) { value ->
                    val target = value.targetEntity?.let(current::targetFor) ?: return@detectSpatialTapGesture
                    val enemy = store.state.enemies.getOrNull(target.visualIndex) ?: return@detectSpatialTapGesture
                    if (store.state.phase == RoundPhase.Playing && !store.state.paused) {
                        store.shoot(enemy.id, target.precision)
                    }
                }
            },
            initial = { content, _ ->
                val created = HarborScene(content)
                try {
                    owner.scene?.close()
                    owner.scene = created
                    created.initialize()
                    created.ensureOpen()
                    scene = created
                } catch (error: Exception) {
                    created.close()
                    if (error is CancellationException) throw error
                    Log.e("HarborGuard", "Unable to initialize harbor volume", error)
                    loadError = "3D 港区加载失败，请关闭并重新打开应用。"
                }
            },
            update = { _, _ ->
                motionFrame
                scene?.sync(store.state, android.os.SystemClock.uptimeMillis())
            },
        )
        if (scene == null && loadError == null) {
            Text("正在搭建 3D 港区…", color = PicoTheme.colorScheme.labelSecondary, fontSize = 23.sp,
                modifier = Modifier.align(Alignment.Center))
        }
        loadError?.let {
            Text(it, color = DockColors.coreOrange, fontSize = 23.sp, fontWeight = FontWeight.Bold,
                modifier = Modifier.align(Alignment.Center).padding(24.dp))
        }
    }
}

private class HarborSceneOwner {
    var disposed = false
    var scene: HarborScene? = null
}

private data class HitTarget(val visualIndex: Int, val precision: Boolean)

private data class EnemyVisual(
    val body: Entity,
    val core: Entity,
    val bodyMaterial: PhysicallyBasedMaterial,
    val coreMaterial: PhysicallyBasedMaterial,
    var key: String = "",
)

private class HarborScene(private val content: SpatialViewContent) : AutoCloseable {
    private val resources = SceneResources()
    private val hitTargets = mutableMapOf<Entity, HitTarget>()
    private val enemyVisuals = mutableListOf<EnemyVisual>()
    private val previousEnemies = mutableMapOf<Int, HarborEnemy>()
    private val audioControllers = mutableListOf<AudioPlayerController>()
    private var hitSound: AudioResource? = null
    private var warningSound: AudioResource? = null
    private var warningSource: Entity? = null
    private var previousDefense = 100

    private val slots = listOf(
        Vector3(-0.50f, -0.05f, 0.20f), Vector3(0.50f, -0.05f, 0.20f),
        Vector3(-0.18f, -0.01f, 0.16f), Vector3(0.18f, -0.01f, 0.16f),
        Vector3(-0.60f, 0.12f, 0.00f), Vector3(0.60f, 0.12f, 0.00f),
        Vector3(-0.25f, 0.11f, -0.04f), Vector3(0.25f, 0.11f, -0.04f),
        Vector3(-0.48f, 0.27f, -0.18f), Vector3(0.48f, 0.27f, -0.18f),
        Vector3(-0.10f, 0.29f, -0.20f), Vector3(0.10f, 0.29f, -0.20f),
    )

    fun ensureOpen() = resources.ensureOpen()

    private suspend fun material(color: Color4, metallic: Float = .08f, roughness: Float = .38f): PhysicallyBasedMaterial =
        withContext(Dispatchers.IO) {
            PhysicallyBasedMaterial.create().also {
                resources.own(it)
                it.setBaseColor(color)
                it.setMetallic(metallic)
                it.setRoughness(roughness)
            }
        }

    private suspend fun mesh(factory: () -> MeshResource): MeshResource = withContext(Dispatchers.IO) {
        resources.own(factory())
    }

    private fun model(mesh: MeshResource, material: Material, position: Vector3): Entity =
        ModelEntity(mesh, material).also { entity ->
            resources.ownEntity { runCatching { entity.removeFromParent() }; if (entity.valid) entity.destroy() }
            entity.components.get<TransformComponent>()?.setPosition(position)
            content.addEntity(entity)
        }

    suspend fun initialize() {
        ensureOpen()
        buildHarbor()
        buildTargets()
        loadUnityModels()
        loadAudio()
        val light = Entity()
        resources.ownEntity { runCatching { light.removeFromParent() }; if (light.valid) light.destroy() }
        light.components.set(DirectionalLightComponent(Color4(1f, .90f, .76f, 1f), 2200f))
        content.addEntity(light)
    }

    private suspend fun buildHarbor() {
        val water = material(Color4(.14f, .30f, .39f, 1f), metallic = .25f, roughness = .20f)
        val dock = material(Color4(.24f, .29f, .34f, 1f), metallic = .18f, roughness = .55f)
        val amber = material(Color4(.78f, .47f, .17f, 1f), metallic = .12f, roughness = .44f)
        val steel = material(Color4(.20f, .30f, .35f, 1f), metallic = .42f, roughness = .30f)
        val lamp = material(Color4(1f, .64f, .24f, 1f), metallic = .04f, roughness = .25f).also {
            it.setEmissiveColor(Color4(.45f, .18f, .03f, 1f))
        }
        model(mesh { MeshResource.createBox(Vector3(1.62f, .025f, .74f), .01f) }, water, Vector3(0f, -.30f, .02f))
        model(mesh { MeshResource.createBox(Vector3(1.56f, .07f, .18f), .015f) }, dock, Vector3(0f, -.235f, -.20f))
        model(mesh { MeshResource.createBox(Vector3(1.50f, .035f, .08f), .01f) }, amber, Vector3(0f, -.18f, -.145f))
        for (x in listOf(-.68f, -.46f, .46f, .68f)) {
            model(mesh { MeshResource.createBox(Vector3(.18f, .12f, .13f), .012f) },
                if (x < 0) amber else steel, Vector3(x, -.12f, -.18f))
        }
        for (x in listOf(-.72f, .72f)) {
            model(mesh { MeshResource.createCylinder(.58f, .018f) }, steel, Vector3(x, .10f, -.25f))
            model(mesh { MeshResource.createBox(Vector3(.34f, .018f, .018f), .005f) }, amber, Vector3(x - if (x < 0) -.13f else .13f, .35f, -.25f))
            model(mesh { MeshResource.createSphere(.035f) }, lamp, Vector3(x, .40f, -.24f))
        }
        warningSource = Entity().also { source ->
            resources.ownEntity { runCatching { source.removeFromParent() }; if (source.valid) source.destroy() }
            source.components.set(TransformComponent().setPosition(Vector3(0f, .04f, .08f)))
            source.components.set(ObjectAudioComponent().apply { volume = .75f })
            content.addEntity(source)
        }
    }

    private suspend fun buildTargets() {
        val bodyMesh = mesh { MeshResource.createCylinder(.14f, .075f) }
        val coreMesh = mesh { MeshResource.createSphere(.034f) }
        val physics = resources.own(PhysicsMaterialResource())
        repeat(4) { index ->
            val bodyPaint = material(Color4(.20f, .30f, .35f, 1f), metallic = .62f, roughness = .25f)
            val corePaint = material(Color4(1f, .64f, .24f, 1f), metallic = .08f, roughness = .18f).also {
                it.setEmissiveColor(Color4(.55f, .20f, .02f, 1f))
            }
            val body = model(bodyMesh, bodyPaint, Vector3(0f, 0f, 0f))
            val core = model(coreMesh, corePaint, Vector3(0f, 0f, .065f))
            body.components.set(InteractableComponent())
            body.components.set(CollisionComponent(
                collisionShape = listOf(resources.own(ShapeResource.createBox(Vector3(.15f, .15f, .12f)))),
                physicsMaterial = physics,
            ))
            core.components.set(InteractableComponent())
            core.components.set(CollisionComponent(
                collisionShape = listOf(resources.own(ShapeResource.createBox(Vector3(.084f, .084f, .084f)))),
                physicsMaterial = physics,
            ))
            body.components.set(ObjectAudioComponent().apply { volume = .72f })
            body.enabled = false
            core.enabled = false
            enemyVisuals += EnemyVisual(body, core, bodyPaint, corePaint)
            hitTargets[body] = HitTarget(index, precision = false)
            hitTargets[core] = HitTarget(index, precision = true)
        }
    }

    private suspend fun loadUnityModels() {
        val placements = listOf(
            Triple("shipping-container-a.glb", Vector3(-.52f, -.13f, -.24f), .22f),
            Triple("shipping-container-b.glb", Vector3(-.30f, -.13f, -.25f), .22f),
            Triple("building-a.glb", Vector3(.47f, -.12f, -.31f), .27f),
            Triple("water-tower.glb", Vector3(.69f, .02f, -.31f), .23f),
            Triple("boat-tug-a.glb", Vector3(-.34f, -.25f, .11f), .27f),
            Triple("ship-cargo-a.glb", Vector3(.40f, -.24f, .10f), .42f),
        )
        placements.forEach { (file, position, scale) ->
            try {
                ensureOpen()
                val entity = Entity.loadSuspend("asset://models/harbor/$file")
                resources.ownEntity { runCatching { entity.removeFromParent() }; if (entity.valid) entity.destroy() }
                val transform = entity.components.get<TransformComponent>() ?: TransformComponent().also { entity.components.set(it) }
                transform.setPosition(position)
                transform.setScaleVector(Vector3(scale, scale, scale))
                content.addEntity(entity)
            } catch (error: Exception) {
                if (error is CancellationException) throw error
                Log.w("HarborGuard", "Unity model unavailable: $file", error)
            }
        }
    }

    private suspend fun loadAudio() {
        try {
            hitSound = withContext(Dispatchers.IO) {
                AudioResource.load("harbor-hit", "asset://audio/hit.wav", LoadType.FROM_ASSETS).also(resources::own)
            }
            warningSound = withContext(Dispatchers.IO) {
                AudioResource.load("harbor-warning", "asset://audio/warning.wav", LoadType.FROM_ASSETS).also(resources::own)
            }
        } catch (error: Exception) {
            if (error is CancellationException) throw error
            Log.w("HarborGuard", "Spatial sound unavailable; game remains playable", error)
        }
    }

    fun targetFor(entity: Entity): HitTarget? = hitTargets[entity]

    fun sync(state: HarborState, now: Long) {
        if (resources.closed) return
        enemyVisuals.forEachIndexed { index, visual ->
            val enemy = state.enemies.getOrNull(index)
            if (enemy == null || state.phase != RoundPhase.Playing) {
                visual.body.enabled = false
                visual.core.enabled = false
                return@forEachIndexed
            }
            visual.body.enabled = true
            visual.core.enabled = true
            val base = slots[enemy.slot.coerceIn(slots.indices)]
            val bob = sin(now / 380.0 + enemy.id * .9).toFloat() * .018f
            val sway = sin(now / 760.0 + enemy.id * 1.7).toFloat() * .025f
            visual.body.components.get<TransformComponent>()?.setPosition(Vector3(base.x + sway, base.y + bob, base.z))
            visual.core.components.get<TransformComponent>()?.setPosition(Vector3(base.x + sway, base.y + bob, base.z + .068f))
            val key = "${enemy.kind}-${enemy.health}-${state.paused}"
            if (visual.key != key) {
                val body = when (enemy.kind) {
                    EnemyKind.Scout -> Color4(.25f, .52f, .56f, 1f)
                    EnemyKind.Raider -> Color4(.20f, .30f, .35f, 1f)
                    EnemyKind.Armored -> Color4(.36f, .38f, .42f, 1f)
                }
                visual.bodyMaterial.setBaseColor(body)
                visual.bodyMaterial.setEmissiveColor(if (state.paused) Color4(0f, 0f, 0f, 1f)
                    else Color4(.03f, .06f, .07f, 1f))
                val pulse = if (enemy.health == 1) Color4(.75f, .10f, .02f, 1f) else Color4(.55f, .20f, .02f, 1f)
                visual.coreMaterial.setEmissiveColor(if (state.paused) Color4(.12f, .08f, .02f, 1f) else pulse)
                visual.key = key
            }
            val previous = previousEnemies[enemy.id]
            if (previous != null && enemy.health < previous.health) {
                hitSound?.let { sound -> runCatching { visual.body.playAudio(sound) }.onSuccess(audioControllers::add) }
            }
        }
        if (state.health < previousDefense) {
            warningSound?.let { sound -> warningSource?.let { source ->
                runCatching { source.playAudio(sound) }.onSuccess(audioControllers::add)
            } }
        }
        previousDefense = state.health
        previousEnemies.clear()
        state.enemies.forEach { previousEnemies[it.id] = it }
    }

    override fun close() {
        if (resources.closed) return
        audioControllers.forEach { runCatching { it.close() } }
        audioControllers.clear()
        resources.close()
        hitTargets.clear()
        enemyVisuals.clear()
        previousEnemies.clear()
    }
}
