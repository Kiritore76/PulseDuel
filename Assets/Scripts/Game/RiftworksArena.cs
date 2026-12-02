using UnityEngine;

namespace PulseDuel
{
    // 三条地面路线 + 中央屋顶环线。壳体厚度约 1.2 米，保留可穿墙的战术捷径。
    public static class RiftworksArena
    {
        public static void Build(Transform root, Material floor, Material wall, Material cover, Material cyan, Material metal)
        {
            new GameObject("Riftworks Layout v3").transform.SetParent(root, false);
            Block(root, "Floor", new Vector3(0, -.3f, 0), new Vector3(ArenaBuilder.Width, .6f, ArenaBuilder.Depth), floor);
            Block(root, "North Boundary", new Vector3(0, 4, 32), new Vector3(73, 8, 1), wall);
            Block(root, "South Boundary", new Vector3(0, 4, -32), new Vector3(73, 8, 1), wall);
            Block(root, "West Boundary", new Vector3(-36, 4, 0), new Vector3(1, 8, 64), wall);
            Block(root, "East Boundary", new Vector3(36, 4, 0), new Vector3(1, 8, 64), wall);

            Building(root, "Central Relay", Vector3.zero, 18, 12, 5, wall, metal, cyan);
            Block(root, "Relay Interior Divider", new Vector3(0, 2.1f, -2), new Vector3(1.2f, 4.2f, 5), cover);
            Block(root, "Relay Interior Console", new Vector3(4, .75f, 2), new Vector3(2.8f, 1.5f, 2.4f), cover, -18);
            Block(root, "Roof West Parapet", new Vector3(-4, 5.55f, -1), new Vector3(4.5f, 1.1f, 1.2f), cover, 12);
            Block(root, "Roof East Parapet", new Vector3(4, 5.55f, 2), new Vector3(4.5f, 1.1f, 1.2f), cover, -12);
            Block(root, "West Skywalk", new Vector3(-11.5f, 4.8f, 1.5f), new Vector3(6, .4f, 3), metal);
            Block(root, "East Skywalk", new Vector3(11.5f, 4.8f, -1.5f), new Vector3(6, .4f, 3), metal);
            Ramp(root, "West Roof Access", new Vector3(-14, 0, -15.5f), new Vector3(-14, 5, 1.5f), 3.4f, wall);
            Ramp(root, "East Roof Access", new Vector3(14, 0, 15.5f), new Vector3(14, 5, -1.5f), 3.4f, wall);

            Building(root, "West Hangar", new Vector3(-23, 0, 9), 10, 16, 3.4f, cover, metal, cyan);
            Building(root, "East Hangar", new Vector3(23, 0, -9), 10, 16, 3.4f, cover, metal, cyan);
            Block(root, "West Hangar Roof Screen", new Vector3(-21, 3.95f, 11), new Vector3(4, 1.1f, 1), wall, 8);
            Block(root, "East Hangar Roof Screen", new Vector3(21, 3.95f, -11), new Vector3(4, 1.1f, 1), wall, -8);
            Ramp(root, "West Hangar Ramp", new Vector3(-30, 0, -5), new Vector3(-30, 3.4f, 6), 3, wall);
            Ramp(root, "East Hangar Ramp", new Vector3(30, 0, 5), new Vector3(30, 3.4f, -6), 3, wall);
            Block(root, "West Hangar Bridge", new Vector3(-28.8f, 3.2f, 6.5f), new Vector3(3.6f, .4f, 3), metal);
            Block(root, "East Hangar Bridge", new Vector3(28.8f, 3.2f, -6.5f), new Vector3(3.6f, .4f, 3), metal);

            // 大型货箱与错位分隔墙：地面绕行较长，穿墙能快速改变交战方向。
            Block(root, "West Cargo Long", new Vector3(-23, 1.7f, -10), new Vector3(10, 3.4f, 3), cover, 12);
            Block(root, "West Cargo Return", new Vector3(-21, 1.7f, -16), new Vector3(6, 3.4f, 3), metal, -12);
            Block(root, "East Cargo Long", new Vector3(23, 1.7f, 10), new Vector3(10, 3.4f, 3), cover, 12);
            Block(root, "East Cargo Return", new Vector3(21, 1.7f, 16), new Vector3(6, 3.4f, 3), metal, -12);
            Block(root, "South Blast Wall", new Vector3(-8, 2, -20), new Vector3(10, 4, 1.2f), wall, -15);
            Block(root, "North Blast Wall", new Vector3(8, 2, 20), new Vector3(10, 4, 1.2f), wall, -15);
            Block(root, "South Wall Return", new Vector3(-3.5f, 2, -18), new Vector3(1.2f, 4, 4), cover, -15);
            Block(root, "North Wall Return", new Vector3(3.5f, 2, 18), new Vector3(1.2f, 4, 4), cover, -15);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(root, "Outer Cover Tall " + side, new Vector3(side * 21, 2, side * 24), new Vector3(5, 4, 3), cover, side * 25);
                Block(root, "Outer Cover Low " + side, new Vector3(side * 16, .65f, side * 25), new Vector3(5, 1.3f, 2), metal, side * -18);
                for (int i = 0; i < 3; i++)
                    Block(root, "Climb Step " + side + "-" + i, new Vector3(side * (6 + i * 1.3f), .3f * (i + 1), side * 12),
                        new Vector3(1.6f, .6f * (i + 1), 2.2f), cover);
            }
            // 保留蹲姿路线，与正门和侧翼路线形成取舍。
            Block(root, "Crouch Passage Beam", new Vector3(0, 1.45f, -12), new Vector3(4, .5f, 2.4f), wall);
            Block(root, "Crouch Passage Left", new Vector3(-2.25f, .85f, -12), new Vector3(.5f, 1.7f, 2.4f), cover);
            Block(root, "Crouch Passage Right", new Vector3(2.25f, .85f, -12), new Vector3(.5f, 1.7f, 2.4f), cover);

            for (int x = -30; x <= 30; x += 6)
                Detail(root, "Floor Guide", new Vector3(x, .008f, 0), new Vector3(.035f, .012f, 61), cyan);
            Detail(root, "Player Spawn Pad", new Vector3(-26, .012f, -23), new Vector3(3, .015f, 3), cyan);
            Detail(root, "Enemy Spawn Pad", new Vector3(26, .012f, 23), new Vector3(3, .015f, 3), cyan);
            var sun = new GameObject("Arena Sun").AddComponent<Light>(); sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(48, -32, 0); sun.type = LightType.Directional;
            sun.intensity = 1.8f; sun.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = new Color(.4f, .46f, .55f);
            StabilizeRoofs(root);
            CentralSecondFloor.Ensure(root, metal, wall, cover, cyan);
        }
        // 修正旧场景中屋面/墙顶共面产生的深度争夺；标记保证不会累计抬高。
        public static bool StabilizeRoofs(Transform root)
        {
            if (root.Find("Roof Stability v1") != null) return false;
            foreach (var roof in root.GetComponentsInChildren<Transform>())
            {
                if (roof.name != "Roof Slab") continue;
                roof.localPosition += Vector3.up * .06f;
                roof.localScale += new Vector3(1.4f, 0, 1.4f);
            }
            new GameObject("Roof Stability v1").transform.SetParent(root, false);
            return true;
        }
        static void Building(Transform root, string name, Vector3 center, float width, float depth, float height,
            Material shell, Material roof, Material accent)
        {
            var group = new GameObject(name).transform; group.SetParent(root, false); group.localPosition = center;
            Block(group, "West Shell", new Vector3(-width * .5f, height * .5f, 0), new Vector3(1.2f, height, depth), shell);
            Block(group, "East Shell", new Vector3(width * .5f, height * .5f, 0), new Vector3(1.2f, height, depth), shell);
            float segment = (width - 4) * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int wing = -1; wing <= 1; wing += 2)
                    Block(group, "Door Wing", new Vector3(wing * (2 + segment * .5f), height * .5f, side * depth * .5f),
                        new Vector3(segment, height, 1.2f), shell);
                Block(group, "Door Header", new Vector3(0, (height + 2.6f) * .5f, side * depth * .5f), new Vector3(4, height - 2.6f, 1.2f), shell);
                Detail(group, "Rift Door Light", new Vector3(0, 2.5f, side * (depth * .5f + .62f)), new Vector3(4, .08f, .04f), accent);
            }
            Block(group, "Roof Slab", new Vector3(0, height - .2f, 0), new Vector3(width, .4f, depth), roof);
            var fill = new GameObject("Interior Fill").AddComponent<Light>(); fill.transform.SetParent(group, false);
            fill.transform.localPosition = new Vector3(0, height - .7f, 0); fill.type = LightType.Point;
            fill.range = Mathf.Max(width, depth); fill.intensity = 3; fill.color = new Color(.4f, .75f, 1); fill.shadows = LightShadows.None;
        }
        static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, float yaw = 0)
        {
            var go = ArenaBuilder.Box(name, parent, position, size, material);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0); return go;
        }
        static void Detail(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        { Block(parent, name, position, size, material).GetComponent<Collider>().enabled = false; }
        static void Ramp(Transform parent, string name, Vector3 low, Vector3 high, float width, Material material)
        {
            var delta = high - low;
            var ramp = Block(parent, name, (low + high) * .5f - Vector3.up * .15f, new Vector3(width, .3f, delta.magnitude), material);
            ramp.transform.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
        }
    }
}
