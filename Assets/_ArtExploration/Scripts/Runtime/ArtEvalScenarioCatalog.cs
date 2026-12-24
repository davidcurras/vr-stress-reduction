using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtExploration
{
    [Serializable]
    public class ArtEvalScenarioInfo
    {
        public string code;
        public string family;
        public string familyName;
        public string displayName;
        public string sceneName;
        public string summary;
        public Sprite thumbnail;
    }

    [CreateAssetMenu(fileName = "ArtEvalScenarioCatalog", menuName = "Art Exploration/Scenario Catalog")]
    public class ArtEvalScenarioCatalog : ScriptableObject
    {
        public List<ArtEvalScenarioInfo> scenarios = new List<ArtEvalScenarioInfo>();
        public Material breathingOrbMaterial;
        public AudioClip ambientForestClip;
        public AudioClip spatialBirdsClip;

        public ArtEvalScenarioInfo FindByCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (string.Equals(scenarios[i].code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return scenarios[i];
                }
            }
            return null;
        }

        public int IndexOfCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return -1;
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (string.Equals(scenarios[i].code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
