using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGSpellCaster : OGRangedWeapon {
            public float spiritCost = 12f;
            public string spellFlag = "spell_fireball";

            void Reset() {
                ammoItemId = string.Empty;
                damage = 18f;
                projectileSpeed = 14f;
            }

            protected override void Fire() {
                var state = OGGameState.Require();
                if (state.data.spirit < spiritCost) {
                    state.Log("精神力不足。");
                    return;
                }

                state.data.spirit -= spiritCost;
                state.UnlockFlag(spellFlag);
                SpawnProjectile();
            }
        }

}
