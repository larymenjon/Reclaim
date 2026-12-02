using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Modelos simples (primitivas) usados quando o prefab real ainda não foi arrastado
    /// para o SettlementSettings. Servem só para o jogo rodar e ser testado.
    /// </summary>
    public static class PlaceholderFactory
    {
        public static GameObject CreatePerson(CitizenKind kind)
        {
            GameObject root = new GameObject(kind + "_Placeholder");
            float height = kind == CitizenKind.Child ? 1.1f : (kind == CitizenKind.Man ? 1.85f : 1.7f);
            Color color = kind == CitizenKind.Man ? new Color(0.25f, 0.42f, 0.7f)
                : kind == CitizenKind.Woman ? new Color(0.75f, 0.3f, 0.35f)
                : new Color(0.95f, 0.8f, 0.3f);

            AddPart(root.transform, PrimitiveType.Capsule, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.55f, height * 0.5f, 0.55f), color);
            return root;
        }

        public static GameObject CreateDog()
        {
            GameObject root = new GameObject("Dog_Placeholder");
            Color fur = new Color(0.5f, 0.34f, 0.2f);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.4f, 0.85f), fur);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.7f, 0.5f), new Vector3(0.3f, 0.3f, 0.3f), fur);
            return root;
        }

        /// <summary>Barraca em A: duas abas inclinadas e o fundo.</summary>
        public static GameObject CreateTent()
        {
            GameObject root = new GameObject("Tent_Placeholder");
            Color canvas = new Color(0.72f, 0.64f, 0.45f);
            const float tilt = 48f;

            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.9f, 1.05f, 0f), new Vector3(0.1f, 2.6f, 3.4f), canvas)
                .localRotation = Quaternion.Euler(0f, 0f, -tilt);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.9f, 1.05f, 0f), new Vector3(0.1f, 2.6f, 3.4f), canvas)
                .localRotation = Quaternion.Euler(0f, 0f, tilt);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(2.4f, 0.1f, 3.4f), new Color(0.3f, 0.26f, 0.2f));
            return root;
        }

        /// <summary>Fogueira: anel de pedras, lenha e chama, com luz que tremula.</summary>
        public static GameObject CreateCampfire()
        {
            GameObject root = new GameObject("Campfire_Placeholder");
            Color stone = new Color(0.42f, 0.4f, 0.37f);
            Color wood = new Color(0.36f, 0.22f, 0.12f);
            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float angle = i * Mathf.PI * 2f / stones;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 0.9f, 0.12f, Mathf.Sin(angle) * 0.9f);
                AddPart(root.transform, PrimitiveType.Cube, position, new Vector3(0.35f, 0.25f, 0.3f), stone)
                    .localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
            }

            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(0.15f, 0.55f, 0.15f), wood)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.15f, 0.55f, 0.15f), wood)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.6f, 0.45f), new Color(1f, 0.55f, 0.12f));

            GameObject lightObject = new GameObject("Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.25f);
            light.range = 9f;
            light.intensity = 2f;
            lightObject.AddComponent<FireLightFlicker>();
            return root;
        }

        /// <summary>Pilha de suprimentos do acampamento: caixas e toras.</summary>
        public static GameObject CreateSupplyPile()
        {
            GameObject root = new GameObject("SupplyPile_Placeholder");
            Color crate = new Color(0.5f, 0.38f, 0.22f);
            Color metal = new Color(0.42f, 0.44f, 0.46f);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.6f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), crate);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.4f, 0.3f, 0.3f), new Vector3(0.7f, 0.6f, 0.6f), metal);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.3f, 1f, 0.1f), new Vector3(0.6f, 0.45f, 0.6f), crate);
            for (int i = 0; i < 3; i++)
            {
                AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0.5f, 0.15f + i * 0.25f, -0.6f), new Vector3(0.22f, 0.7f, 0.22f), new Color(0.4f, 0.26f, 0.14f))
                    .localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            return root;
        }

        /// <summary>Túmulo: monte de terra e uma cruz de madeira.</summary>
        public static GameObject CreateGrave()
        {
            GameObject root = new GameObject("Grave_Placeholder");
            Color dirt = new Color(0.33f, 0.25f, 0.18f);
            Color wood = new Color(0.45f, 0.33f, 0.2f);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.4f), new Vector3(0.8f, 0.2f, 1.6f), dirt);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.45f), new Vector3(0.1f, 1.1f, 0.1f), wood);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.8f, -0.45f), new Vector3(0.55f, 0.1f, 0.1f), wood);
            return root;
        }

        /// <summary>Carga nas costas: feixe de toras (madeira) ou caixa de sucata.</summary>
        public static GameObject CreateCarryBundle(bool wood)
        {
            GameObject root = new GameObject(wood ? "WoodBundle_Placeholder" : "ScrapBundle_Placeholder");
            if (wood)
            {
                Color bark = new Color(0.4f, 0.26f, 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    AddPart(root.transform, PrimitiveType.Cylinder, new Vector3((i - 1) * 0.16f, i == 1 ? 0.12f : 0f, 0f), new Vector3(0.14f, 0.4f, 0.14f), bark)
                        .localRotation = Quaternion.Euler(90f, 0f, 0f);
                }

                return root;
            }

            AddPart(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.45f, 0.35f, 0.3f), new Color(0.45f, 0.45f, 0.47f));
            return root;
        }

        /// <summary>Anel no chão embaixo do morador selecionado.</summary>
        public static GameObject CreateSelectionRing()
        {
            GameObject root = new GameObject("SelectionRing");
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(1.3f, 0.015f, 1.3f), new Color(0.95f, 0.72f, 0.15f));
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.016f, 1f), new Color(0.1f, 0.1f, 0.09f));
            return root;
        }

        private static Transform AddPart(Transform parent, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Renderer>().material.color = color;
            return part.transform;
        }
    }
}
