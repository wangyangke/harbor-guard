package com.spatial.demo2.ui.harbor

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.runtime.withFrameNanos
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.pico.spatial.ui.design.Button
import com.pico.spatial.ui.design.PicoTheme
import com.pico.spatial.ui.design.Text
import com.pico.spatial.ui.platform.containers.LocalSpatialNavigator
import com.spatial.demo2.domain.model.HarborGameEngine
import com.spatial.demo2.domain.model.RoundPhase
import com.spatial.demo2.ui.harbor.HarborViewModel
import kotlinx.coroutines.delay

internal object DockColors {
    val harborWater = Color(0xFF244C63) // design-style: fixed-figma-color harborWater
    val containerAmber = Color(0xFFC7772B) // design-style: fixed-figma-color containerAmber
    val targetSteel = Color(0xFF334C59) // design-style: fixed-figma-color targetSteel
    val coreOrange = Color(0xFFFFA63D) // design-style: fixed-figma-color coreOrange
    val successMint = Color(0xFF68E0A4) // design-style: fixed-figma-color successMint
}

@Composable
fun HarborGuardApp(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    val navigator = LocalSpatialNavigator.current
    var motionFrame by remember { mutableLongStateOf(0L) }

    LaunchedEffect(Unit) { navigator.openHarborWorkspace() }
    LaunchedEffect(state.phase, state.stage, state.paused) {
        while (state.phase == RoundPhase.Playing && !state.paused) {
            val scale = store.state.stageSpec?.attackScale ?: 1f
            delay((3_200L * scale).toLong().coerceAtLeast(1_500L))
            store.enemyAttack()
        }
    }
    LaunchedEffect(state.phase, state.stage) {
        if (state.phase == RoundPhase.WaveBreak) {
            delay(5_000)
            store.nextStage()
        }
    }
    LaunchedEffect(state.phase, state.paused) {
        while (state.phase == RoundPhase.Playing && !state.paused) {
            withFrameNanos { motionFrame++ }
        }
    }

    Box(modifier.fillMaxSize().padding(24.dp)) {
        HarborVolume(store, motionFrame, Modifier.fillMaxSize())
        HeaderBar(store, Modifier.align(Alignment.TopCenter).fillMaxWidth())
        when (state.phase) {
            RoundPhase.Briefing -> Briefing(store, Modifier.align(Alignment.Center))
            RoundPhase.Playing, RoundPhase.WaveBreak -> BattleOverlay(store, Modifier.align(Alignment.BottomCenter))
            RoundPhase.Victory, RoundPhase.Defeat -> Result(store, Modifier.align(Alignment.Center))
        }
        if (state.paused) {
            Column(Modifier.align(Alignment.Center), horizontalAlignment = Alignment.CenterHorizontally) {
                Text("战斗暂停", color = PicoTheme.colorScheme.labelPrimary, fontSize = 44.sp, fontWeight = FontWeight.Bold)
                Text("三个空间窗口会保留当前进度", color = PicoTheme.colorScheme.labelSecondary, fontSize = 23.sp)
                Spacer(Modifier.height(18.dp))
                Button(onClick = store::togglePause) { Text("继续守卫") }
            }
        }
    }
}

@Composable
private fun HeaderBar(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    Row(modifier, horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
        Column {
            Text("码头守卫 · 潮线联防", color = PicoTheme.colorScheme.labelPrimary,
                fontSize = 34.sp, fontWeight = FontWeight.Bold)
            Text(if (state.stage == 0) "北港 07 待命" else "第 ${state.stage} / 8 关 · ${state.stageSpec?.name}",
                color = DockColors.coreOrange, fontSize = 22.sp, fontWeight = FontWeight.Bold)
        }
        Row(horizontalArrangement = Arrangement.spacedBy(28.dp)) {
            HudMetric("防线", "${state.health}", if (state.health <= 30) DockColors.coreOrange else DockColors.successMint)
            HudMetric("弹药", "%02d / 08".format(state.ammo), DockColors.coreOrange)
            HudMetric("得分", "%05d".format(state.score), PicoTheme.colorScheme.labelPrimary)
            HudMetric("连击", "×${state.combo}", DockColors.successMint)
        }
    }
}

@Composable
private fun HudMetric(label: String, value: String, accent: Color) {
    Column(horizontalAlignment = Alignment.End) {
        Text(label, color = PicoTheme.colorScheme.labelSecondary, fontSize = 16.sp)
        Text(value, color = accent, fontSize = 25.sp, fontWeight = FontWeight.Bold)
    }
}

@Composable
private fun Briefing(store: HarborViewModel, modifier: Modifier = Modifier) {
    Column(modifier.width(760.dp), horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Text("守住北港 07", color = DockColors.coreOrange, fontSize = 52.sp, fontWeight = FontWeight.Bold)
        Text("八关 · 97 名敌人 · 三层纵深码头", color = PicoTheme.colorScheme.labelPrimary, fontSize = 27.sp)
        Text("看向机械目标并捏合射击。发光核心造成双倍伤害；每个目标突破都会损伤防线。",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 23.sp)
        Spacer(Modifier.height(10.dp))
        Button(onClick = store::start, modifier = Modifier.width(280.dp).height(64.dp)) { Text("开始守卫") }
        Text("最高分 ${store.profile.bestScore} · 上方教官窗口会自动讲解一次",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 19.sp)
    }
}

@Composable
private fun BattleOverlay(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    Column(modifier.fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(12.dp)) {
        Text(
            if (state.phase == RoundPhase.WaveBreak) "区域安全，5 秒后进入下一关"
            else "${state.message} · 本关 ${state.resolvedInStage}/${state.stageSpec?.enemies ?: 0}",
            color = PicoTheme.colorScheme.labelPrimary, fontSize = 20.sp, fontWeight = FontWeight.Bold,
        )
        Row(horizontalArrangement = Arrangement.spacedBy(14.dp)) {
            Button(onClick = store::reload, enabled = state.ammo < HarborGameEngine.MagazineSize && state.phase == RoundPhase.Playing) {
                Text("换弹")
            }
            Button(onClick = store::togglePause, enabled = state.phase == RoundPhase.Playing) { Text("暂停 / 继续") }
            val navigator = LocalSpatialNavigator.current
            Button(onClick = navigator::openHarborWorkspace) { Text("展开全部窗口") }
        }
    }
}

@Composable
private fun Result(store: HarborViewModel, modifier: Modifier = Modifier) {
    val state = store.state
    val victory = state.phase == RoundPhase.Victory
    Column(modifier.width(720.dp), horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Text(if (victory) "码头安全" else "防线失守",
            color = if (victory) DockColors.successMint else DockColors.coreOrange,
            fontSize = 52.sp, fontWeight = FontWeight.Bold)
        Text("本局 ${state.score} 分 · 到达第 ${state.stage} 关", color = PicoTheme.colorScheme.labelPrimary,
            fontSize = 30.sp, fontWeight = FontWeight.Bold)
        Text("命中率 ${state.accuracy}% · 最高连击 ${state.bestCombo} · 射击 ${state.shots} 次",
            color = PicoTheme.colorScheme.labelSecondary, fontSize = 23.sp)
        Text("本局已保存到右侧守卫航海日志", color = DockColors.successMint, fontSize = 20.sp)
        Button(onClick = store::start, modifier = Modifier.width(260.dp).height(62.dp)) { Text("再守一次") }
    }
}
