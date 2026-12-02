using UnityEngine;

namespace PulseDuel
{
    // 在原中央建筑内增设二层；保留 5.06 米屋顶与已验证的外部路线。
    public static class CentralSecondFloor
    {
        public const float Height = 2.4f;
        public static bool Ensure(Transform environment, Material floor, Material wall, Material cover, Material cyan)
        {
            var building = environment.Find("Central Relay");
            if (building == null) return false;
            var existing = building.Find("Second Floor Layout");
            if (existing != null) return EnsureNavigationRamp(existing);
            // 南侧门扩大为两层开口，上层接阳台。保留旧门楣但停用，便于对照。
            foreach (Transform part in building)
                if (part.name == "Door Header" && part.localPosition.z < 0) part.gameObject.SetActive(false);
            var root = new GameObject("Second Floor Layout").transform; root.SetParent(building, false);
            Box(root, "Upper Door Lintel", new Vector3(0, 4.775f, -6), new Vector3(4, .45f, 1.2f), wall);
            // 三块楼板围出西北侧楼梯洞口，避免楼梯与楼板相互堵塞。
            Box(root, "Upper Floor South", new Vector3(0, 2.275f, -1.35f), new Vector3(16.6f, .25f, 7.9f), floor);
            Box(root, "Upper Floor North", new Vector3(0, 2.275f, 5), new Vector3(16.6f, .25f, .6f), floor);
            Box(root, "Upper Landing", new Vector3(3.15f, 2.275f, 3.65f), new Vector3(10.3f, .25f, 2.1f), floor);
            const int steps = 12;
            float run = 5.2f / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = (i + 1) * .2f;
                Box(root, "Interior Stair " + (i + 1), new Vector3(-7.2f + (i + .5f) * run, top * .5f, 3.65f),
                    new Vector3(run, top, 2), wall);
            }
            Box(root, "Stairwell Guard", new Vector3(-5.2f, 2.95f, 2.52f), new Vector3(5.8f, 1.1f, .16f), cover);
            Box(root, "South Balcony", new Vector3(0, 2.275f, -7.3f), new Vector3(5, .25f, 4), floor);
            Box(root, "Balcony Front Rail", new Vector3(0, 2.95f, -9.2f), new Vector3(5, 1.1f, .16f), cover);
            Box(root, "Balcony Left Rail", new Vector3(-2.42f, 2.95f, -7.3f), new Vector3(.16f, 1.1f, 3.8f), cover);
            Box(root, "Balcony Right Rail", new Vector3(2.42f, 2.95f, -7.3f), new Vector3(.16f, 1.1f, 3.8f), cover);
            Box(root, "Balcony Left Support", new Vector3(-2.3f, 1.075f, -9), new Vector3(.25f, 2.15f, .25f), wall);
            Box(root, "Balcony Right Support", new Vector3(2.3f, 1.075f, -9), new Vector3(.25f, 2.15f, .25f), wall);
            Box(root, "Upper Room Cover", new Vector3(4.8f, 2.85f, 1.2f), new Vector3(2.5f, .9f, .7f), cover);
            var strip = Box(root, "Second Floor Accent", new Vector3(0, 2.43f, -7), new Vector3(.05f, .02f, 3), cyan);
            strip.GetComponent<Collider>().enabled = false;
            var light = new GameObject("Upper Floor Fill").AddComponent<Light>(); light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(-3, 4.25f, 0); light.range = 12; light.intensity = 2;
            light.type = LightType.Point; light.color = new Color(.35f, .65f, 1); light.shadows = LightShadows.None;
            EnsureNavigationRamp(root);
            return true;
        }
        static bool EnsureNavigationRamp(Transform root)
        {
            if (root.Find("Stair Navigation Ramp") != null) return false;
            // 细台阶供 CharacterController 碰撞；NavMesh 使用连续坡面，避免体素化把台阶切成孤岛。
            var low = new Vector3(-7.3f, 0, 3.65f);
            var high = new Vector3(-1.9f, Height, 3.65f);
            var delta = high - low;
            var ramp = new GameObject("Stair Navigation Ramp").transform; ramp.SetParent(root, false);
            ramp.localPosition = (low + high) * .5f - Vector3.up * .12f;
            ramp.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            ramp.localScale = new Vector3(2, .24f, delta.magnitude);
            return true;
        }
        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            ArenaBuilder.Box(name, parent, position, size, material);
    }
}
