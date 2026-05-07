using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    [InitializeOnLoad]
    public static class OGEditorTestAgent {
        const string RequestPath = "Temp/onegame_editor_test_request.json";
        const string ResponsePath = "Temp/onegame_editor_test_response.json";
        const string LogPath = "Logs/onegame_editor_test_agent.log";

        static bool isRunning;

        static OGEditorTestAgent() {
            EditorApplication.update -= PollRequest;
            EditorApplication.update += PollRequest;
        }

        static void PollRequest() {
            if (isRunning || EditorApplication.isCompiling || EditorApplication.isUpdating) {
                return;
            }

            var requestFullPath = ProjectPath(RequestPath);
            if (!File.Exists(requestFullPath)) {
                return;
            }

            isRunning = true;
            TestRequest request = null;
            try {
                request = JsonUtility.FromJson<TestRequest>(File.ReadAllText(requestFullPath));
                if (request == null || string.IsNullOrEmpty(request.action)) {
                    return;
                }

                File.Delete(requestFullPath);
                RunRequest(request);
            }
            catch (Exception ex) {
                if (request == null) {
                    request = new TestRequest { id = "unknown", action = "unknown" };
                }

                WriteResult(request, "failed", ex.Message, ex.ToString());
            }
            finally {
                isRunning = false;
            }
        }

        static void RunRequest(TestRequest request) {
            if (request == null || string.IsNullOrEmpty(request.action)) {
                throw new ArgumentException("Empty editor test request.");
            }

            AppendLog("START " + request.id + " " + request.action);
            var startedAt = DateTime.Now;
            try {
                switch (request.action) {
                    case "generate-greybox":
                        OGPrototypeWorldGenerator.GenerateGreybox();
                        break;
                    case "generate-and-validate-greybox":
                        OGPrototypeWorldGenerator.GenerateGreybox();
                        OGPrototypeGreyboxValidator.ValidateGreyboxBatch();
                        OGPrototypeRouteValidator.ValidateRouteBatch();
                        OGPrototypeRuntimeSmokeValidator.ValidateRuntimeSmokeBatch();
                        break;
                    case "normalize-colliders":
                        OGPrototypeColliderNormalizer.NormalizeGreyboxCollidersBatch();
                        break;
                    case "normalize-and-validate-colliders":
                        OGPrototypeColliderNormalizer.NormalizeGreyboxCollidersBatch();
                        OGPrototypeGreyboxValidator.ValidateGreyboxBatch();
                        break;
                    case "protect-bng-colliders":
                        OGBngPrefabColliderProtector.ProtectBngPrefabCollidersBatch();
                        break;
                    case "validate-greybox":
                        OGPrototypeGreyboxValidator.ValidateGreyboxBatch();
                        break;
                    case "validate-route":
                        OGPrototypeRouteValidator.ValidateRouteBatch();
                        break;
                    case "validate-runtime-smoke":
                        OGPrototypeRuntimeSmokeValidator.ValidateRuntimeSmokeBatch();
                        break;
                    case "generate-bng-weapon-test":
                        OGBNGWeaponTestSceneBuilder.GenerateBNGWeaponQuickTestBatch();
                        break;
                    case "validate-bng-weapon-test":
                        OGBNGWeaponTestSceneBuilder.ValidateBNGWeaponQuickTestBatch();
                        break;
                    case "generate-and-validate-bng-weapon-test":
                        OGBNGWeaponTestSceneBuilder.GenerateBNGWeaponQuickTestBatch();
                        OGBNGWeaponTestSceneBuilder.ValidateBNGWeaponQuickTestBatch();
                        break;
                    case "install-bng-tutorial-weapons":
                        OGBNGTutorialWeaponInstaller.InstallBNGWeaponsIntoTutorialBatch();
                        break;
                    case "validate-bng-tutorial-weapons":
                        OGBNGTutorialWeaponInstaller.ValidateBNGTutorialWeaponsBatch();
                        break;
                    case "install-and-validate-bng-tutorial-weapons":
                        OGBNGTutorialWeaponInstaller.InstallBNGWeaponsIntoTutorialBatch();
                        OGBNGTutorialWeaponInstaller.ValidateBNGTutorialWeaponsBatch();
                        break;
                    case "install-body-slot-authoring":
                        OGBodySlotAuthoringInstaller.InstallBodySlotAuthoringBatch();
                        break;
                    case "validate-body-slot-authoring":
                        OGBodySlotAuthoringInstaller.ValidateBodySlotAuthoringBatch();
                        break;
                    case "install-and-validate-body-slot-authoring":
                        OGBodySlotAuthoringInstaller.InstallAndValidateBodySlotAuthoringBatch();
                        break;
                    case "validate-ui-preview":
                        OGUIPrototypeGenerator.ValidateUIPrototypeBatch();
                        break;
                    case "all-greybox":
                        OGPrototypeGreyboxValidator.ValidateGreyboxBatch();
                        OGPrototypeRouteValidator.ValidateRouteBatch();
                        OGPrototypeRuntimeSmokeValidator.ValidateRuntimeSmokeBatch();
                        break;
                    default:
                        throw new ArgumentException("Unknown editor test action: " + request.action);
                }

                var elapsed = (DateTime.Now - startedAt).TotalSeconds.ToString("0.0");
                WriteResult(request, "passed", "Editor test passed in " + elapsed + "s.", "");
                AppendLog("PASS " + request.id + " " + request.action + " " + elapsed + "s");
            }
            catch (Exception ex) {
                WriteResult(request, "failed", ex.Message, ex.ToString());
                AppendLog("FAIL " + request.id + " " + request.action + " " + ex.Message);
            }
        }

        static void WriteResult(TestRequest request, string status, string message, string details) {
            var result = new TestResult {
                id = request.id,
                action = request.action,
                status = status,
                message = message,
                details = details,
                completedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            var responseFullPath = ProjectPath(ResponsePath);
            Directory.CreateDirectory(Path.GetDirectoryName(responseFullPath));
            File.WriteAllText(responseFullPath, JsonUtility.ToJson(result, true));
        }

        static void AppendLog(string line) {
            var logFullPath = ProjectPath(LogPath);
            Directory.CreateDirectory(Path.GetDirectoryName(logFullPath));
            File.AppendAllText(logFullPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line + Environment.NewLine);
        }

        static string ProjectPath(string relativePath) {
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, relativePath);
        }

        [Serializable]
        public class TestRequest {
            public string id;
            public string action;
            public string createdAt;
        }

        [Serializable]
        public class TestResult {
            public string id;
            public string action;
            public string status;
            public string message;
            public string details;
            public string completedAt;
        }
    }
}
