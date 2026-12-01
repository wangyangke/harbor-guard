package com.spatial.demo2.ui.harbor

import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel

@Composable
fun HarborScreen(
    viewModel: HarborViewModel = viewModel(factory = HarborViewModel.factory(LocalContext.current)),
    modifier: Modifier = Modifier,
) {
    val uiState by viewModel.uiState.collectAsStateWithLifecycle()
    uiState.game.phase
    HarborGuardApp(viewModel, modifier)
}
