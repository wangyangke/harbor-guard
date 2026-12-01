package com.spatial.demo2.domain.model

enum class RoundPhase { Briefing, Playing, WaveBreak, Victory, Defeat }

enum class EnemyKind { Scout, Raider, Armored }

data class CampaignStage(
    val name: String,
    val brief: String,
    val enemies: Int,
    val maxActive: Int,
    val slotCount: Int,
    val spawnIntervalSeconds: Float,
    val attackScale: Float,
    val armorEvery: Int,
) {
    fun enemyKind(index: Int): EnemyKind = when {
        armorEvery > 0 && (index + 1) % armorEvery == 0 -> EnemyKind.Armored
        index % 3 == 1 -> EnemyKind.Scout
        else -> EnemyKind.Raider
    }
}

data class HarborEnemy(
    val id: Int,
    val slot: Int,
    val kind: EnemyKind,
    val maxHealth: Int,
    val health: Int = maxHealth,
) {
    val alive: Boolean get() = health > 0
}

data class HarborState(
    val phase: RoundPhase = RoundPhase.Briefing,
    val paused: Boolean = false,
    val stage: Int = 0,
    val health: Int = 100,
    val ammo: Int = HarborGameEngine.MagazineSize,
    val score: Int = 0,
    val shots: Int = 0,
    val hits: Int = 0,
    val combo: Int = 0,
    val bestCombo: Int = 0,
    val kills: Int = 0,
    val escaped: Int = 0,
    val spawnedInStage: Int = 0,
    val resolvedInStage: Int = 0,
    val enemies: List<HarborEnemy> = emptyList(),
    val message: String = "码头警报待命。打开上方教官窗口可听玩法。",
) {
    val wave: Int get() = stage
    val accuracy: Int get() = if (shots == 0) 0 else hits * 100 / shots
    val activeEnemies: Int get() = enemies.count(HarborEnemy::alive)
    val stageSpec: CampaignStage? get() = HarborGameEngine.Stages.getOrNull(stage - 1)
    val remainingInStage: Int get() = (stageSpec?.enemies ?: 0) - resolvedInStage
}

/** Deterministic campaign rules shared by every spatial window and the 3D scene. */
class HarborGameEngine {
    fun start(): HarborState = beginStage(HarborState(phase = RoundPhase.Playing), 1)

    fun fire(state: HarborState, enemyId: Int, precision: Boolean): HarborState {
        if (state.phase != RoundPhase.Playing || state.paused) return state
        if (state.ammo == 0) return state.copy(message = "弹匣已空，先换弹。")
        val enemy = state.enemies.firstOrNull { it.id == enemyId && it.alive }
            ?: return miss(state)
        val damage = if (precision) PrecisionDamage else ArmorDamage
        val updated = enemy.copy(health = (enemy.health - damage).coerceAtLeast(0))
        val combo = state.combo + 1
        val multiplier = 1 + (combo / 4).coerceAtMost(3)
        val points = (if (precision) 150 else 100) * multiplier
        var next = state.copy(
            ammo = state.ammo - 1,
            score = state.score + points,
            shots = state.shots + 1,
            hits = state.hits + 1,
            combo = combo,
            bestCombo = maxOf(state.bestCombo, combo),
            enemies = state.enemies.map { if (it.id == enemyId) updated else it },
            message = when {
                updated.alive -> "命中${kindName(enemy.kind)}装甲，核心仍在发光。"
                precision -> "核心击破！+$points 分"
                else -> "目标击破！+$points 分"
            },
        )
        if (!updated.alive) next = resolveEnemy(next, enemyId, escaped = false)
        return next
    }

    fun miss(state: HarborState): HarborState {
        if (state.phase != RoundPhase.Playing || state.paused) return state
        if (state.ammo == 0) return state.copy(message = "弹匣已空，先换弹。")
        return state.copy(
            ammo = state.ammo - 1,
            shots = state.shots + 1,
            combo = 0,
            message = "射偏了，连击中断。稳住准星再开火。",
        )
    }

    fun reload(state: HarborState): HarborState {
        if (state.phase != RoundPhase.Playing || state.paused || state.ammo == MagazineSize) return state
        return state.copy(ammo = MagazineSize, message = "换弹完成，弹匣 $MagazineSize / $MagazineSize。")
    }

    /** An enemy that attacks has crossed the defense line and is resolved for this stage. */
    fun enemyAttack(state: HarborState, enemyId: Int): HarborState {
        if (state.phase != RoundPhase.Playing || state.paused) return state
        val enemy = state.enemies.firstOrNull { it.id == enemyId && it.alive } ?: return state
        val health = (state.health - EnemyDamage).coerceAtLeast(0)
        if (health == 0) {
            return state.copy(
                phase = RoundPhase.Defeat,
                health = 0,
                combo = 0,
                escaped = state.escaped + 1,
                enemies = state.enemies.filterNot { it.id == enemyId },
                message = "防线失守。战绩已经保存，调整策略再守一次。",
            )
        }
        return resolveEnemy(
            state.copy(health = health, combo = 0, message = "${kindName(enemy.kind)}突破防线，防线 -$EnemyDamage。"),
            enemyId,
            escaped = true,
        )
    }

    fun nextStage(state: HarborState): HarborState =
        if (state.phase != RoundPhase.WaveBreak || state.stage >= Stages.size) state
        else beginStage(state.copy(phase = RoundPhase.Playing), state.stage + 1)

    fun togglePause(state: HarborState): HarborState =
        if (state.phase != RoundPhase.Playing) state
        else state.copy(
            paused = !state.paused,
            message = if (state.paused) "守卫继续。" else "战斗已暂停。",
        )

    private fun resolveEnemy(state: HarborState, enemyId: Int, escaped: Boolean): HarborState {
        val resolved = state.resolvedInStage + 1
        val remaining = state.enemies.filterNot { it.id == enemyId }
        val total = state.stageSpec?.enemies ?: return state
        if (resolved >= total) {
            val isFinal = state.stage == Stages.size
            return state.copy(
                phase = if (isFinal) RoundPhase.Victory else RoundPhase.WaveBreak,
                health = if (isFinal) state.health else (state.health + IntermissionRecovery).coerceAtMost(100),
                kills = state.kills + if (escaped) 0 else 1,
                escaped = state.escaped + if (escaped) 1 else 0,
                resolvedInStage = resolved,
                enemies = emptyList(),
                message = if (isFinal) "终港安全！八关 97 名敌人已经全部结算。"
                    else "${state.stageSpec?.name}守住了，防线修复 $IntermissionRecovery 点。",
            )
        }
        return spawnToCapacity(
            state.copy(
                kills = state.kills + if (escaped) 0 else 1,
                escaped = state.escaped + if (escaped) 1 else 0,
                resolvedInStage = resolved,
                enemies = remaining,
            ),
        )
    }

    private fun beginStage(state: HarborState, number: Int): HarborState {
        val spec = Stages[number - 1]
        return spawnToCapacity(
            state.copy(
                phase = RoundPhase.Playing,
                paused = false,
                stage = number,
                ammo = MagazineSize,
                spawnedInStage = 0,
                resolvedInStage = 0,
                enemies = emptyList(),
                message = "第 $number 关 · ${spec.name}：${spec.brief}",
            ),
        )
    }

    private fun spawnToCapacity(state: HarborState): HarborState {
        val spec = state.stageSpec ?: return state
        val open = (spec.maxActive - state.enemies.size).coerceAtLeast(0)
        val count = minOf(open, spec.enemies - state.spawnedInStage)
        if (count == 0) return state
        val occupied = state.enemies.mapTo(mutableSetOf()) { it.slot }
        var cursor = state.spawnedInStage
        val additions = buildList {
            repeat(count) {
                val id = cursor++
                val kind = spec.enemyKind(id)
                val slot = (0 until spec.slotCount)
                    .map { (it + id * 3) % spec.slotCount }
                    .first { it !in occupied }
                occupied += slot
                val armor = when (kind) {
                    EnemyKind.Scout -> 1
                    EnemyKind.Raider -> 2
                    EnemyKind.Armored -> 3
                }
                add(HarborEnemy(id = id, slot = slot, kind = kind, maxHealth = armor))
            }
        }
        return state.copy(spawnedInStage = cursor, enemies = state.enemies + additions)
    }

    companion object {
        const val MagazineSize = 8
        const val EnemyDamage = 18
        const val IntermissionRecovery = 12
        const val ArmorDamage = 1
        const val PrecisionDamage = 2

        val Stages = listOf(
            CampaignStage("晨光前哨", "近处单目标 · 熟悉移动目标", 5, 1, 4, 2f, 1.20f, 0),
            CampaignStage("货箱通道", "中距离目标 · 装甲敌人首次出现", 7, 2, 8, 1.8f, 1.12f, 4),
            CampaignStage("仓储警戒", "远处目标加入 · 留意红色预警", 9, 2, 12, 1.6f, 1.04f, 3),
            CampaignStage("吊装码头", "三目标交替 · 优先处理高位侦察", 11, 3, 12, 1.45f, .97f, 3),
            CampaignStage("油罐防线", "装甲增援 · 精准命中节省弹药", 13, 3, 12, 1.3f, .90f, 2),
            CampaignStage("暮色封锁", "攻击加快 · 换弹时留意新目标", 15, 3, 12, 1.15f, .84f, 2),
            CampaignStage("蓝夜守望", "四目标并发 · 快速切换视线", 17, 4, 12, 1f, .78f, 2),
            CampaignStage("终港决战", "最后增援 · 守住全部防线", 20, 4, 12, .85f, .72f, 2),
        )
        val WaveSizes: List<Int> get() = Stages.map(CampaignStage::enemies)
        val TotalEnemies: Int get() = Stages.sumOf(CampaignStage::enemies)

        fun kindName(kind: EnemyKind): String = when (kind) {
            EnemyKind.Scout -> "侦察机"
            EnemyKind.Raider -> "突袭机"
            EnemyKind.Armored -> "装甲机"
        }
    }
}
