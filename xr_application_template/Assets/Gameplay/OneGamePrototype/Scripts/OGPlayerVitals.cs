using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGPlayerVitals : MonoBehaviour {
            public float hungerDrainPerMinute = 1f;
            public float thirstDrainPerMinute = 1.2f;
            public float staminaRegenPerSecond = 5f;

            void Update() {
                var state = OGGameState.Require();
                var environment = OGPlayerEnvironmentSensor.Require();
                float dt = Time.deltaTime;
                state.data.hunger = Mathf.Max(0f, state.data.hunger - hungerDrainPerMinute * dt / 60f);
                state.data.thirst = Mathf.Max(0f, state.data.thirst - thirstDrainPerMinute * environment.thirstDrainMultiplier * dt / 60f);
                state.data.stamina = Mathf.Min(100f, state.data.stamina + staminaRegenPerSecond * dt);
                environment.ApplyContinuousEffects(state, dt);

                if (state.data.hunger <= 0f || state.data.thirst <= 0f) {
                    state.DamagePlayer(2f * dt);
                }
            }
        }

}
