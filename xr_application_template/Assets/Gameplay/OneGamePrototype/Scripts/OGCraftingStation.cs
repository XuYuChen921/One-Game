using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGCraftingStation : OGInteractable {
            public string recipeId;
            public string stationType = "工作台";
            public string requiredItemA = "wood";
            public int requiredCountA = 2;
            public string requiredItemB = "stone";
            public int requiredCountB = 1;
            public string outputItemId = "simple_tool";
            public string outputItemName = "简易工具";

            public override void Interact(GameObject actor) {
                var state = OGGameState.Require();
                var recipe = ResolveRecipe();
                if (recipe != null) {
                    CraftRecipe(state, recipe);
                    return;
                }

                if (state.HasItem(requiredItemA, requiredCountA) && state.HasItem(requiredItemB, requiredCountB)) {
                    state.RemoveItem(requiredItemA, requiredCountA);
                    state.RemoveItem(requiredItemB, requiredCountB);
                    state.AddItem(outputItemId, outputItemName, 1, 1);
                    state.Log(stationType + " 制作完成：" + outputItemName);
                }
                else {
                    state.Log(stationType + " 需要 " + OGTextCatalog.ItemName(requiredItemA) + " 和 " + OGTextCatalog.ItemName(requiredItemB));
                }
            }

            OGRecipeDefinition ResolveRecipe() {
                if (!string.IsNullOrEmpty(recipeId)) {
                    var recipe = OGDefinitionCatalog.FindRecipe(recipeId);
                    if (recipe != null) {
                        return recipe;
                    }
                }

                return OGDefinitionCatalog.FindRecipeForStationAndOutput(stationType, outputItemId);
            }

            void CraftRecipe(OGGameState state, OGRecipeDefinition recipe) {
                if (recipe.requiredItems != null) {
                    for (int i = 0; i < recipe.requiredItems.Count; i++) {
                        var required = recipe.requiredItems[i];
                        if (required == null || string.IsNullOrEmpty(required.itemId) || required.count <= 0) {
                            continue;
                        }

                        if (!state.HasItem(required.itemId, required.count)) {
                            state.Log(stationType + " 需要 " + recipe.RequirementSummary());
                            return;
                        }
                    }

                    for (int i = 0; i < recipe.requiredItems.Count; i++) {
                        var required = recipe.requiredItems[i];
                        if (required == null || string.IsNullOrEmpty(required.itemId) || required.count <= 0) {
                            continue;
                        }

                        state.RemoveItem(required.itemId, required.count);
                    }
                }

                string resultName = OGTextCatalog.ItemName(recipe.outputItemId);
                int resultCount = Mathf.Max(1, recipe.outputCount);
                int resultMaxStack = recipe.outputMaxStackOverride > 0
                    ? recipe.outputMaxStackOverride
                    : OGDefinitionCatalog.ItemMaxStack(recipe.outputItemId, 1);

                state.AddItem(recipe.outputItemId, resultName, resultCount, resultMaxStack);
                state.Log(stationType + " 制作完成：" + resultName);
            }
        }

}
