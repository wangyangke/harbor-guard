package com.spatial.demo2.platform

import android.app.Application
import com.pico.spatial.ui.foundation.dsl.SpatialAppScope
import com.pico.spatial.ui.foundation.dsl.launch
import com.pico.spatial.ui.platform.stub.SpatialLaunchActivity
import com.spatial.demo2.data.repository.HarborProfileRepository
import com.spatial.demo2.ui.harbor.HarborViewModel
import com.spatial.demo2.ui.harbor.harborWorkspace

class DemoApplication : Application() {
    override fun onCreate() {
        super.onCreate()
        HarborRuntime.store = HarborViewModel(HarborProfileRepository(this))
        launch(::mainApp)
    }
}

class LaunchActivity : SpatialLaunchActivity()

private object HarborRuntime {
    lateinit var store: HarborViewModel
}

fun mainApp(scope: SpatialAppScope) = with(scope) {
    harborWorkspace(scope, HarborRuntime.store)
}
