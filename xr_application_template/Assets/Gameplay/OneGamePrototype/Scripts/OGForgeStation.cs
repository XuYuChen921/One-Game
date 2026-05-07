using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGForgeStation : OGCraftingStation {
            void Reset() {
                recipeId = "forge_blackstone_ingot";
                stationType = "熔炉";
                requiredItemA = "ore_blackstone";
                requiredCountA = 2;
                requiredItemB = "wood";
                requiredCountB = 1;
                outputItemId = "ingot_blackstone";
                outputItemName = "黑石锭";
            }
        }

}
