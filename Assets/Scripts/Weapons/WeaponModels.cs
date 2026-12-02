using UnityEngine;

namespace PulseDuel
{
    public static class WeaponModels
    {
        public static Transform Build(Transform parent, WeaponDefinition weapon, Material metal, Material energy,
            bool firstPerson, out Transform muzzle, out GameObject flash)
        {
            var root = new GameObject(weapon.Name + " Model").transform;
            root.SetParent(parent, false);
            root.localPosition = firstPerson ? new Vector3(.26f, -.24f, .43f) : new Vector3(.5f, 1.1f, .25f);
            if (!firstPerson) root.localScale = Vector3.one * .8f;
            float length = weapon.Kind == WeaponKind.Sniper ? .7f : weapon.Kind == WeaponKind.Pistol ? .2f : .42f;
            if (weapon.IsMelee)
            {
                Part("Handle", root, new Vector3(0, -.03f, 0), new Vector3(.08f, .08f, .25f), metal);
                Part("Guard", root, new Vector3(0, 0, .13f), new Vector3(.2f, .04f, .06f), metal);
                Part("Energy Blade", root, new Vector3(0, 0, .38f), new Vector3(.09f, .025f, .45f), energy);
            }
            else
            {
                Part("Receiver", root, Vector3.zero, new Vector3(.15f, .16f, length), metal);
                Part("Barrel", root, new Vector3(0, .015f, length * .7f), new Vector3(.07f, .07f, length * .65f), metal);
                Part("Energy Rail", root, new Vector3(0, .09f, .03f), new Vector3(.07f, .02f, length), energy);
                Part("Grip", root, new Vector3(0, -.12f, -.05f), new Vector3(.09f, .2f, .12f), metal);
                if (weapon.Kind == WeaponKind.Sniper)
                {
                    Part("Scope", root, new Vector3(0, .19f, 0), new Vector3(.12f, .12f, .32f), metal);
                    Part("Scope Lens", root, new Vector3(0, .19f, .17f), new Vector3(.1f, .1f, .02f), energy);
                }
                if (weapon.Kind == WeaponKind.Smg)
                    Part("SMG Magazine", root, new Vector3(0, -.18f, .12f), new Vector3(.09f, .27f, .12f), energy);
            }
            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = new Vector3(0, .015f, weapon.IsMelee ? .62f : length * 1.05f);
            flash = Part("Muzzle Flash", muzzle, Vector3.zero, new Vector3(.12f, .12f, .2f), energy);
            if (firstPerson && !weapon.IsMelee)
            {
                var light = flash.AddComponent<Light>(); light.type = LightType.Point;
                light.color = new Color(.2f, .8f, 1); light.intensity = 1.4f; light.range = 2;
                light.shadows = LightShadows.None;
            }
            flash.SetActive(false);
            return root;
        }
        static GameObject Part(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = ArenaBuilder.Box(name, parent, position, scale, material);
            go.layer = 2; go.GetComponent<Collider>().enabled = false;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
