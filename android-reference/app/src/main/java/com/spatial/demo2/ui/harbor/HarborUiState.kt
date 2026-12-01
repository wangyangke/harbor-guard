package com.spatial.demo2.ui.harbor

import com.spatial.demo2.data.repository.HarborProfile
import com.spatial.demo2.domain.model.HarborState

data class HarborUiState(
    val game: HarborState,
    val profile: HarborProfile,
    val voiceRequest: Int,
    val voicePlaying: Boolean,
)

sealed interface HarborEvent {
    data object Start : HarborEvent
    data object Reload : HarborEvent
    data object TogglePause : HarborEvent
    data object PlayIntro : HarborEvent
    data object SkipIntro : HarborEvent
    data class Shoot(val enemyId: Int, val precision: Boolean) : HarborEvent
}
