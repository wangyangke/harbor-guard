package com.spatial.demo2.data.repository

import android.content.Context
import com.spatial.demo2.domain.model.HarborState
import com.spatial.demo2.domain.model.RoundPhase

data class HarborProfile(
    val playerName: String = "港区守卫员 01",
    val bestScore: Int = 0,
    val runs: Int = 0,
    val wins: Int = 0,
    val bestAccuracy: Int = 0,
    val bestCombo: Int = 0,
    val furthestStage: Int = 0,
    val fewestVictoryShots: Int = 0,
    val introSeen: Boolean = false,
)

class HarborProfileRepository(context: Context) {
    private val preferences = context.getSharedPreferences("harbor-guard", Context.MODE_PRIVATE)

    fun load(): HarborProfile = HarborProfile(
        playerName = preferences.getString(PlayerKey, null)?.takeIf(String::isNotBlank) ?: "港区守卫员 01",
        bestScore = preferences.getInt(BestScoreKey, 0).coerceAtLeast(0),
        runs = preferences.getInt(RunsKey, 0).coerceAtLeast(0),
        wins = preferences.getInt(WinsKey, 0).coerceAtLeast(0),
        bestAccuracy = preferences.getInt(AccuracyKey, 0).coerceIn(0, 100),
        bestCombo = preferences.getInt(ComboKey, 0).coerceAtLeast(0),
        furthestStage = preferences.getInt(StageKey, 0).coerceIn(0, 8),
        fewestVictoryShots = preferences.getInt(ShotsKey, 0).coerceAtLeast(0),
        introSeen = preferences.getBoolean(IntroKey, false),
    )

    fun record(state: HarborState): HarborProfile {
        val current = load()
        val won = state.phase == RoundPhase.Victory
        val bestShots = when {
            !won -> current.fewestVictoryShots
            current.fewestVictoryShots == 0 -> state.shots
            else -> minOf(current.fewestVictoryShots, state.shots)
        }
        preferences.edit()
            .putInt(BestScoreKey, maxOf(current.bestScore, state.score))
            .putInt(RunsKey, current.runs + 1)
            .putInt(WinsKey, current.wins + if (won) 1 else 0)
            .putInt(AccuracyKey, maxOf(current.bestAccuracy, state.accuracy))
            .putInt(ComboKey, maxOf(current.bestCombo, state.bestCombo))
            .putInt(StageKey, maxOf(current.furthestStage, state.stage))
            .putInt(ShotsKey, bestShots)
            .apply()
        return load()
    }

    fun markIntroSeen(): HarborProfile {
        preferences.edit().putBoolean(IntroKey, true).apply()
        return load()
    }

    private companion object {
        const val PlayerKey = "player-name-v1"
        const val BestScoreKey = "best-score-v1"
        const val RunsKey = "runs-v1"
        const val WinsKey = "wins-v1"
        const val AccuracyKey = "best-accuracy-v1"
        const val ComboKey = "best-combo-v1"
        const val StageKey = "furthest-stage-v1"
        const val ShotsKey = "fewest-victory-shots-v1"
        const val IntroKey = "intro-seen-v1"
    }
}
