using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGGunWeapon : OGRangedWeapon {
            void Reset() {
                ammoItemId = "bullet_basic";
                damage = 22f;
                projectileSpeed = 35f;
            }
        }

}
