package com.spatial.demo2.ui.harbor

import android.content.Context
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.spatial.demo2.data.repository.HarborProfileRepository
import com.spatial.demo2.domain.model.HarborGameEngine
import com.spatial.demo2.domain.model.HarborState
import com.spatial.demo2.domain.model.RoundPhase
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow

class HarborViewModel(private val records: HarborProfileRepository) : ViewModel() {
    private val engine = HarborGameEngine()
    private var attackCursor = 0
    private var resultRecorded = false

    var state by mutableStateOf(HarborState())
        private set
    var profile by mutableStateOf(records.load())
        private set
    var voiceRequest by mutableIntStateOf(0)
        private set
    var voicePlaying by mutableStateOf(false)
        private set
    private val mutableUiState = MutableStateFlow(snapshot())
    val uiState = mutableUiState.asStateFlow()

    val bestScore: Int get() = profile.bestScore

    fun start() {
        attackCursor = 0
        resultRecorded = false
        update(engine.start())
    }

    fun shoot(enemyId: Int, precision: Boolean = false) = update(engine.fire(state, enemyId, precision))
    fun miss() = update(engine.miss(state))
    fun reload() = update(engine.reload(state))
    fun togglePause() = update(engine.togglePause(state))
    fun nextStage() = update(engine.nextStage(state))
    fun nextWave() = nextStage()

    fun enemyAttack() {
        val alive = state.enemies.filter { it.alive }
        if (alive.isEmpty()) return
        val enemy = alive[attackCursor++ % alive.size]
        update(engine.enemyAttack(state, enemy.id))
    }

    fun requestIntro() {
        voicePlaying = true
        voiceRequest += 1
        publish()
    }

    fun finishIntro() {
        voicePlaying = false
        if (!profile.introSeen) profile = records.markIntroSeen()
        publish()
    }

    fun skipIntro() = finishIntro()

    private fun update(next: HarborState) {
        state = next
        if (!resultRecorded && (next.phase == RoundPhase.Victory || next.phase == RoundPhase.Defeat)) {
            resultRecorded = true
            profile = records.record(next)
        }
        publish()
    }

    fun onEvent(event: HarborEvent) {
        when (event) {
            HarborEvent.Start -> start()
            HarborEvent.Reload -> reload()
            HarborEvent.TogglePause -> togglePause()
            HarborEvent.PlayIntro -> requestIntro()
            HarborEvent.SkipIntro -> skipIntro()
            is HarborEvent.Shoot -> shoot(event.enemyId, event.precision)
        }
    }

    private fun snapshot() = HarborUiState(state, profile, voiceRequest, voicePlaying)
    private fun publish() { mutableUiState.value = snapshot() }

    companion object {
        fun factory(context: Context): ViewModelProvider.Factory = viewModelFactory {
            initializer { HarborViewModel(HarborProfileRepository(context.applicationContext)) }
        }
    }
}
