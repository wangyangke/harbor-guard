package com.spatial.demo2.ui.harbor

import android.media.MediaPlayer
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.pico.spatial.ui.design.Button
import com.pico.spatial.ui.design.LinearProgressIndicator
import com.pico.spatial.ui.design.PicoTheme
import com.pico.spatial.ui.design.Text
import com.pico.spatial.ui.foundation.dsl.DefaultWindowContainer
import com.pico.spatial.ui.foundation.dsl.Form
import com.pico.spatial.ui.foundation.dsl.Placement
import com.pico.spatial.ui.foundation.dsl.SpatialAppScope
import com.pico.spatial.ui.foundation.dsl.WindowContainer
import com.pico.spatial.ui.foundation.dsl.WindowContainerSize
import com.pico.spatial.ui.foundation.dsl.WorldScale
import com.pico.spatial.ui.platform.containers.SpatialNavigator
import com.pico.spatial.ui.platform.resize.CaptionBarType
import com.pico.spatial.ui.platform.resize.ContainerResizeType
import com.spatial.demo2.domain.model.HarborGameEngine
import com.spatial.demo2.domain.model.RoundPhase
import com.spatial.demo2.ui.harbor.HarborViewModel

internal const val MISSION_WINDOW = "harbor-mission"
internal const val RECORDS_WINDOW = "harbor-records"
internal const val COACH_WINDOW = "harbor-coach"
private const val WORKSPACE_TAG = "harbor-session"

internal fun SpatialNavigator.openHarborWorkspace() {
    listOf(MISSION_WINDOW, RECORDS_WINDOW, COACH_WINDOW).forEach { openWindowContainer(it, WORKSPACE_TAG) }
}

fun harborWorkspace(scope: SpatialAppScope, store: HarborViewModel) = with(scope) {
    DefaultWindowContainer {
        PicoTheme {
            HarborScreen(store, Modifier.windowConstraints(width = 1440.dp, height = 920.dp, depth = 720.dp))
        }
    }
    WindowContainer(
        id = MISSION_WINDOW,
        form = Form.Planar,
        defaultSize = WindowContainerSize(width = 560.dp, height = 720.dp),
        resizeType = ContainerResizeType.ContentSize,
        worldScale = WorldScale.Fixed,
        defaultCaptionBarType = CaptionBarType.Default,
        placement = { containers.firstOrNull { it.id == "Default" }?.let { Placement.left(it, 24.dp) } ?: Placement.none() },
    ) {
        PicoTheme { MissionWindow(store, Modifier.windowConstraints(width = 560.dp, height = 720.dp)) }
    }
    WindowContainer(
        id = RECORDS_WINDOW,
        form = Form.Planar,
        defaultSize = WindowContainerSize(width = 560.dp, height = 720.dp),
        resizeType = ContainerResizeType.ContentSize,
        worldScale = WorldScale.Fixed,
        defaultCaptionBarType = CaptionBarType.Default,
        placement = { containers.firstOrNull { it.id == "Default" }?.let { Placement.right(it, 24.dp) } ?: Placement.none() },
    ) {
        PicoTheme { RecordsWindow(store, Modifier.windowConstraints(width = 560.dp, height = 720.dp)) }
    }
    WindowContainer(
        id = COACH_WINDOW,
        form = Form.Planar,
        defaultSize = WindowContainerSize(width = 720.dp, height = 330.dp),
        resizeType = ContainerResizeType.ContentSize,
        worldScale = WorldScale.Fixed,
        defaultCaptionBarType = CaptionBarType.Default,
        placement = { containers.firstOrNull { it.id == "Default" }?.let { Placement.top(it, 24.dp) } ?: Placement.none() },
    ) {
        PicoTheme { CoachWindow(store, Modifier.windowConstraints(width = 720.dp, height = 330.dp)) }
    }
}

@Composable
private fun MissionWindow(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    Column(modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(24.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Text("港区任务", color = PicoTheme.colorScheme.labelPrimary, fontSize = 34.sp, fontWeight = FontWeight.Bold)
        Text("八关推进路线与当前突破进度", color = PicoTheme.colorScheme.labelSecondary, fontSize = 20.sp)
        val total = state.stageSpec?.enemies ?: HarborGameEngine.Stages.first().enemies
        val progress = if (state.stage == 0) 0f else state.resolvedInStage.toFloat() / total
        Text(if (state.stage == 0) "尚未出发" else "第 ${state.stage} 关 · ${state.resolvedInStage} / $total",
            color = DockColors.coreOrange, fontSize = 25.sp, fontWeight = FontWeight.Bold)
        LinearProgressIndicator(progress = { progress.coerceIn(0f, 1f) }, modifier = Modifier.fillMaxWidth())
        HarborGameEngine.Stages.forEachIndexed { index, stage ->
            val number = index + 1
            val marker = when {
                state.phase == RoundPhase.Victory || number < state.stage -> "✓"
                number == state.stage -> "▶"
                else -> "○"
            }
            val color = when {
                state.phase == RoundPhase.Victory || number < state.stage -> DockColors.successMint
                number == state.stage -> DockColors.coreOrange
                else -> PicoTheme.colorScheme.labelSecondary
            }
            Text("$marker $number. ${stage.name} · ${stage.enemies} 敌 · 并发 ${stage.maxActive}",
                color = color, fontSize = 20.sp, fontWeight = if (number == state.stage) FontWeight.Bold else FontWeight.Normal)
        }
        Text(state.message, color = PicoTheme.colorScheme.labelPrimary, fontSize = 19.sp)
    }
}

@Composable
private fun RecordsWindow(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    val profile = store.profile
    Column(modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(24.dp),
        verticalArrangement = Arrangement.spacedBy(18.dp)) {
        Text("守卫航海日志", color = PicoTheme.colorScheme.labelPrimary, fontSize = 34.sp, fontWeight = FontWeight.Bold)
        Text("当前玩家 · ${profile.playerName}", color = DockColors.coreOrange, fontSize = 23.sp, fontWeight = FontWeight.Bold)
        Text("当前得分 %05d".format(state.score), color = PicoTheme.colorScheme.labelPrimary,
            fontSize = 40.sp, fontWeight = FontWeight.Bold)
        Text("命中率 ${state.accuracy}% · 连击 ×${state.combo} · 击破 ${state.kills}",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 21.sp)
        Text("个人最佳", color = PicoTheme.colorScheme.labelPrimary, fontSize = 26.sp, fontWeight = FontWeight.Bold)
        Text("最高分 ${profile.bestScore}\n最远第 ${profile.furthestStage.coerceAtLeast(1)} 关\n最佳命中率 ${profile.bestAccuracy}%\n最高连击 ${profile.bestCombo}",
            color = DockColors.successMint, fontSize = 22.sp)
        Text(if (profile.fewestVictoryShots == 0) "完整通关最少射击 · 尚无记录"
            else "完整通关最少射击 · ${profile.fewestVictoryShots} 次",
            color = PicoTheme.colorScheme.labelPrimary, fontSize = 21.sp, fontWeight = FontWeight.Bold)
        Text("已完成 ${profile.runs} 局 · 完整守住 ${profile.wins} 局\n每次胜利或失守都会自动保存到本机。",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 19.sp)
    }
}

@Composable
private fun CoachWindow(store: HarborViewModel, modifier: Modifier = Modifier) {
    VoicePlayback(store)
    Column(modifier.fillMaxSize().padding(24.dp), verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Text("港区语音教官", color = PicoTheme.colorScheme.labelPrimary, fontSize = 30.sp, fontWeight = FontWeight.Bold)
        Text("看向机械目标，核心发光后捏合射击；核心命中造成双倍伤害。弹药低时及时换弹，优先处理靠近的红色预警目标。",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 21.sp)
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            Button(onClick = store::requestIntro, modifier = Modifier.width(220.dp)) {
                Text(if (store.voicePlaying) "重新播放" else "播放说明")
            }
            Button(onClick = store::skipIntro, enabled = store.voicePlaying, modifier = Modifier.width(150.dp)) { Text("跳过") }
        }
    }
}

@Composable
private fun VoicePlayback(store: HarborViewModel) {
    val context = LocalContext.current
    var player by remember { mutableStateOf<MediaPlayer?>(null) }
    DisposableEffect(Unit) {
        onDispose { player?.release(); player = null }
    }
    LaunchedEffect(Unit) {
        if (!store.profile.introSeen) store.requestIntro()
    }
    LaunchedEffect(store.voiceRequest) {
        if (store.voiceRequest == 0) return@LaunchedEffect
        player?.release()
        player = runCatching {
            val media = MediaPlayer()
            context.assets.openFd("audio/harbor_intro.wav").use { descriptor ->
                media.setDataSource(descriptor.fileDescriptor, descriptor.startOffset, descriptor.length)
            }
            media.setOnCompletionListener { finished ->
                finished.release()
                if (player === finished) player = null
                store.finishIntro()
            }
            media.prepare()
            media.start()
            media
        }.getOrElse {
            store.finishIntro()
            null
        }
    }
    LaunchedEffect(store.voicePlaying) {
        if (!store.voicePlaying) {
            player?.release()
            player = null
        }
    }
}
