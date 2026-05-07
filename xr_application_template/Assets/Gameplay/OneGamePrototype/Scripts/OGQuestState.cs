using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    [Serializable]
        public class OGQuestState {
            public string questId;
            public bool started;
            public bool completed;
        }

}
