package com.pasukalu.tokyoplatformxr.content

import android.util.Log
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import com.pasukalu.tokyoplatformxr.R
import com.pico.spatial.core.ecs.DirectionalLightComponent
import com.pico.spatial.core.ecs.Entity
import com.pico.spatial.core.ecs.TransformComponent
import com.pico.spatial.core.math.Color4
import com.pico.spatial.core.math.Vector3
import com.pico.spatial.ui.foundation.content.SpatialView
import kotlinx.coroutines.delay
import kotlinx.coroutines.CancellationException

private const val TAG = "WP03S_GLB"
private const val ASSET_2026 = "asset://models/2026-sample.glb"
private const val ASSET_2126 = "asset://models/2126-sample.glb"

/**
 * WP-03S: minimal direct-GLB loading into a Stage, no Spatial Editor bundle.
 * Loads asynchronously with Entity.loadSuspend, mounts under one root Entity,
 * and destroys the previous root on era switch/disposal.
 */
private class EraState {
    val era = mutableStateOf(2026)
    var switching = false

    fun switchTo(year: Int) {
        if (switching || (year != 2026 && year != 2126) || year == era.value) return
        switching = true
        Log.i(TAG, "ERA_SWITCH_REQUEST from=${era.value} to=$year")
        era.value = year
        switching = false
    }
}

@Composable
fun HomeStage() {
    val state = remember { EraState() }

    // Start the sample's timer only after 2026 is mounted successfully.
    val readyYear = remember { mutableStateOf<Int?>(null) }
    LaunchedEffect(readyYear.value) {
        if (readyYear.value == 2026) {
            delay(8000)
            state.switchTo(2126)
        }
    }

    // key() forces a fresh SpatialView -> a fresh suspend initial() load; the old one is disposed.
    key(state.era.value) { YearScene(state.era.value) { readyYear.value = it } }
}

@Composable
private fun YearScene(year: Int, onLoaded: (Int) -> Unit) {
    val loaded = remember { mutableStateOf<Entity?>(null) }
    val uri = if (year == 2026) ASSET_2026 else ASSET_2126

    DisposableEffect(year) {
        onDispose {
            loaded.value?.let { old ->
                Log.i(TAG, "RELEASE_OLD_MODEL era=$year")
                old.destroy(true)
            }
            loaded.value = null
        }
    }

    SpatialView(
        modifier = Modifier.fillMaxSize(),
        initial = { content, _ ->
            Log.i(TAG, "LOAD_START era=$year uri=$uri")
            try {
                // Entity.loadSuspend dispatches native model loading off the UI thread.
                val model = Entity.loadSuspend(uri)

                // GLB was exported with Three.js right-handed Y-up world transforms in metres.
                // Stage uses the same handedness/metres with Y=0 at the real floor, so keep 1:1 scale.
                model.components[TransformComponent::class.java]?.apply {
                    setPosition(Vector3(0f, 0f, 0f))
                }

                // Minimal environment lighting for the imported PBR materials.
                val sun = Entity().apply {
                    components.set(
                        DirectionalLightComponent(
                            Color4(1f, 0.96f, 0.9f, 1f),
                            2000f,
                            true,
                        )
                    )
                }

                val root = Entity().apply {
                    addChild(sun)
                    addChild(model)
                }
                content.addEntity(root)
                loaded.value = root
                Log.i(TAG, "LOAD_OK era=$year root=$root")
                onLoaded(year)
            } catch (cancelled: CancellationException) {
                throw cancelled
            } catch (t: Throwable) {
                Log.e(TAG, "LOAD_FAIL era=$year uri=$uri error=${t.message}", t)
            }
        },
    )
}
