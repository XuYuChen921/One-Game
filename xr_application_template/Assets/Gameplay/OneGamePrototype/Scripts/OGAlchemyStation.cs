using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGAlchemyStation : OGCraftingStation {
            void Reset() {
                recipeId = "alchemy_minor_potion";
                stationType = "炼药炉";
                requiredItemA = "herb";
                requiredCountA = 2;
                requiredItemB = "water_flask";
                requiredCountB = 1;
                outputItemId = "potion_minor";
                outputItemName = "小型药剂";
            }
        }

}
