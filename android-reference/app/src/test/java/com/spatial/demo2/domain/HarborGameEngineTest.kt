package com.spatial.demo2.domain.model

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class HarborGameEngineTest {
    private val engine = HarborGameEngine()

    @Test
    fun eightStagesResolveAllNinetySevenEnemies() {
        var state = engine.start()
        var observed = 0
        HarborGameEngine.Stages.forEachIndexed { stageIndex, spec ->
            assertEquals(stageIndex + 1, state.stage)
            assertTrue(state.activeEnemies <= spec.maxActive)
            while (state.phase == RoundPhase.Playing) {
                if (state.ammo == 0) state = engine.reload(state)
                val enemy = state.enemies.first()
                state = engine.fire(state, enemy.id, precision = true)
                if (state.enemies.none { it.id == enemy.id }) observed++
                assertTrue(state.activeEnemies <= spec.maxActive)
            }
            assertEquals(spec.enemies, state.resolvedInStage)
            if (stageIndex < HarborGameEngine.Stages.lastIndex) state = engine.nextStage(state)
        }
        assertEquals(HarborGameEngine.TotalEnemies, observed)
        assertEquals(97, HarborGameEngine.TotalEnemies)
        assertEquals(RoundPhase.Victory, state.phase)
        assertEquals(8, state.stage)
        assertEquals(100, state.accuracy)
    }

    @Test
    fun ammoPauseAndEnemyBreakthroughsStayBounded() {
        var state = engine.start()
        repeat(HarborGameEngine.MagazineSize) { state = engine.miss(state) }
        assertEquals(0, state.ammo)
        val emptyShots = state.shots
        state = engine.miss(state)
        assertEquals(emptyShots, state.shots)
        state = engine.reload(state)
        assertEquals(HarborGameEngine.MagazineSize, state.ammo)

        state = engine.togglePause(state)
        val paused = state
        state = engine.enemyAttack(state, state.enemies.first().id)
        assertEquals(paused, state)
        state = engine.togglePause(state)

        while (state.phase != RoundPhase.Defeat) {
            state = if (state.phase == RoundPhase.WaveBreak) engine.nextStage(state)
            else engine.enemyAttack(state, state.enemies.first().id)
        }
        assertEquals(0, state.health)
        assertEquals(RoundPhase.Defeat, state.phase)
        assertTrue(state.escaped > 0)
    }

    @Test
    fun everyStageStartsWithItsConfiguredActiveCap() {
        var state = engine.start()
        HarborGameEngine.Stages.forEachIndexed { index, spec ->
            assertEquals(minOf(spec.enemies, spec.maxActive), state.activeEnemies)
            while (state.phase == RoundPhase.Playing) {
                val enemy = state.enemies.first()
                state = engine.fire(state, enemy.id, precision = true)
                if (state.ammo == 0 && state.phase == RoundPhase.Playing) state = engine.reload(state)
            }
            if (index < HarborGameEngine.Stages.lastIndex) state = engine.nextStage(state)
        }
    }
}
