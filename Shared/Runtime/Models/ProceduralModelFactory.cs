using Monopoly.Shared.Config;
using UnityEngine;

namespace Monopoly.Shared.Models
{
    public static class ProceduralModelFactory
    {
        private static Shader _cachedShader;

        public static Material CreateMaterial(Color color, float smoothness = 0.4f, float metallic = 0.1f)
        {
            if (_cachedShader == null)
            {
                _cachedShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_cachedShader == null) _cachedShader = Shader.Find("Standard");
                if (_cachedShader == null) _cachedShader = Shader.Find("Sprites/Default");
            }

            var mat = new Material(_cachedShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static GameObject CreateDefaultModel(string objectKey, Transform parent, Color accentColor)
        {
            switch (objectKey)
            {
                case StandardModelKeys.BoardBase:
                    return CreateBoardBase(parent);
                case StandardModelKeys.BoardCenterpiece:
                    return CreateCenterpiece(parent);
                case StandardModelKeys.TokenPlayer0:
                    return CreateToken(parent, accentColor, 0);
                case StandardModelKeys.TokenPlayer1:
                    return CreateToken(parent, accentColor, 1);
                case StandardModelKeys.TokenPlayer2:
                    return CreateToken(parent, accentColor, 2);
                case StandardModelKeys.TokenPlayer3:
                    return CreateToken(parent, accentColor, 3);
                case StandardModelKeys.House:
                    return CreateHouse(parent, new Color(0.12f, 0.70f, 0.25f));
                case StandardModelKeys.Hotel:
                    return CreateHotel(parent, new Color(0.85f, 0.15f, 0.18f));
                case StandardModelKeys.Dice:
                    return CreateDice(parent);
                case StandardModelKeys.TileCorner:
                    return CreateTileBase(parent, 1.5f, 1.5f, new Color(0.95f, 0.94f, 0.88f));
                case StandardModelKeys.TileStandard:
                    return CreateTileBase(parent, 1.0f, 1.5f, new Color(0.96f, 0.96f, 0.92f));
                default:
                    return CreateGenericLandmark(parent, accentColor);
            }
        }

        private static GameObject CreateBoardBase(Transform parent)
        {
            var root = new GameObject("BoardBase");
            root.transform.SetParent(parent, false);

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "Slab";
            slab.transform.SetParent(root.transform, false);
            slab.transform.localScale = new Vector3(13.2f, 0.4f, 13.2f);
            slab.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            slab.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.14f, 0.22f, 0.18f), 0.3f, 0.1f);

            var centerMat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            centerMat.name = "InnerField";
            centerMat.transform.SetParent(root.transform, false);
            centerMat.transform.localScale = new Vector3(9.2f, 0.06f, 9.2f);
            centerMat.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            centerMat.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.83f, 0.91f, 0.84f), 0.2f, 0f);

            return root;
        }

        private static GameObject CreateCenterpiece(Transform parent)
        {
            var root = new GameObject("BoardCenterpiece");
            root.transform.SetParent(parent, false);

            var goldMat = CreateMaterial(new Color(0.92f, 0.74f, 0.22f), 0.8f, 0.7f);
            var marbleMat = CreateMaterial(new Color(0.95f, 0.94f, 0.90f), 0.5f, 0.05f);

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.transform.SetParent(root.transform, false);
            pedestal.transform.localScale = new Vector3(2.0f, 0.2f, 2.0f);
            pedestal.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            pedestal.GetComponent<Renderer>().sharedMaterial = marbleMat;

            var spire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spire.transform.SetParent(root.transform, false);
            spire.transform.localScale = new Vector3(0.45f, 1.0f, 0.45f);
            spire.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            spire.GetComponent<Renderer>().sharedMaterial = goldMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.transform.SetParent(root.transform, false);
            crown.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            crown.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            crown.GetComponent<Renderer>().sharedMaterial = goldMat;

            return root;
        }

        private static GameObject CreateToken(Transform parent, Color color, int styleIndex)
        {
            var root = new GameObject($"Token_{styleIndex}");
            root.transform.SetParent(parent, false);

            var mat = CreateMaterial(color, 0.7f, 0.4f);

            var baseDisk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisk.transform.SetParent(root.transform, false);
            baseDisk.transform.localScale = new Vector3(0.42f, 0.06f, 0.42f);
            baseDisk.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            baseDisk.GetComponent<Renderer>().sharedMaterial = mat;

            switch (styleIndex % 4)
            {
                case 0: // Pawn / Crown
                    var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    body.transform.SetParent(root.transform, false);
                    body.transform.localScale = new Vector3(0.24f, 0.28f, 0.24f);
                    body.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                    body.GetComponent<Renderer>().sharedMaterial = mat;

                    var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    head.transform.SetParent(root.transform, false);
                    head.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
                    head.transform.localPosition = new Vector3(0f, 0.68f, 0f);
                    head.GetComponent<Renderer>().sharedMaterial = mat;
                    break;

                case 1: // Car
                    var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    chassis.transform.SetParent(root.transform, false);
                    chassis.transform.localScale = new Vector3(0.32f, 0.16f, 0.48f);
                    chassis.transform.localPosition = new Vector3(0f, 0.20f, 0f);
                    chassis.GetComponent<Renderer>().sharedMaterial = mat;

                    var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cabin.transform.SetParent(root.transform, false);
                    cabin.transform.localScale = new Vector3(0.26f, 0.14f, 0.24f);
                    cabin.transform.localPosition = new Vector3(0f, 0.35f, -0.02f);
                    cabin.GetComponent<Renderer>().sharedMaterial = mat;
                    break;

                case 2: // Tower / Rook
                    var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    tower.transform.SetParent(root.transform, false);
                    tower.transform.localScale = new Vector3(0.26f, 0.34f, 0.26f);
                    tower.transform.localPosition = new Vector3(0f, 0.40f, 0f);
                    tower.GetComponent<Renderer>().sharedMaterial = mat;

                    var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    top.transform.SetParent(root.transform, false);
                    top.transform.localScale = new Vector3(0.32f, 0.12f, 0.32f);
                    top.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                    top.GetComponent<Renderer>().sharedMaterial = mat;
                    break;

                default: // Diamond / Crystal
                    var gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    gem.transform.SetParent(root.transform, false);
                    gem.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
                    gem.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                    gem.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                    gem.GetComponent<Renderer>().sharedMaterial = mat;
                    break;
            }

            return root;
        }

        private static GameObject CreateHouse(Transform parent, Color color)
        {
            var root = new GameObject("House");
            root.transform.SetParent(parent, false);
            var mat = CreateMaterial(color, 0.3f, 0.05f);

            var walls = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walls.transform.SetParent(root.transform, false);
            walls.transform.localScale = new Vector3(0.22f, 0.18f, 0.22f);
            walls.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            walls.GetComponent<Renderer>().sharedMaterial = mat;

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(root.transform, false);
            roof.transform.localScale = new Vector3(0.26f, 0.12f, 0.26f);
            roof.transform.localPosition = new Vector3(0f, 0.21f, 0f);
            roof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            roof.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color * 0.8f, 0.3f, 0.05f);

            return root;
        }

        private static GameObject CreateHotel(Transform parent, Color color)
        {
            var root = new GameObject("Hotel");
            root.transform.SetParent(parent, false);
            var mat = CreateMaterial(color, 0.4f, 0.1f);

            var mainBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mainBlock.transform.SetParent(root.transform, false);
            mainBlock.transform.localScale = new Vector3(0.42f, 0.36f, 0.28f);
            mainBlock.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            mainBlock.GetComponent<Renderer>().sharedMaterial = mat;

            var penthouse = GameObject.CreatePrimitive(PrimitiveType.Cube);
            penthouse.transform.SetParent(root.transform, false);
            penthouse.transform.localScale = new Vector3(0.26f, 0.14f, 0.20f);
            penthouse.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            penthouse.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.95f, 0.78f, 0.20f), 0.6f, 0.5f);

            return root;
        }

        private static GameObject CreateDice(Transform parent)
        {
            var root = new GameObject("Dice");
            root.transform.SetParent(parent, false);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(root.transform, false);
            cube.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            cube.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.98f, 0.98f, 0.96f), 0.6f, 0.05f);

            var pipMat = CreateMaterial(new Color(0.12f, 0.12f, 0.14f), 0.3f, 0f);
            var pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pip.transform.SetParent(root.transform, false);
            pip.transform.localScale = new Vector3(0.12f, 0.04f, 0.12f);
            pip.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            pip.GetComponent<Renderer>().sharedMaterial = pipMat;

            return root;
        }

        private static GameObject CreateTileBase(Transform parent, float width, float depth, Color color)
        {
            var root = new GameObject("TileBase");
            root.transform.SetParent(parent, false);

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.SetParent(root.transform, false);
            slab.transform.localScale = new Vector3(width - 0.04f, 0.12f, depth - 0.04f);
            slab.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            slab.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color, 0.2f, 0f);

            return root;
        }

        private static GameObject CreateGenericLandmark(Transform parent, Color color)
        {
            var root = new GameObject("Landmark");
            root.transform.SetParent(parent, false);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.transform.SetParent(root.transform, false);
            pillar.transform.localScale = new Vector3(0.35f, 0.5f, 0.35f);
            pillar.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            pillar.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color, 0.5f, 0.2f);

            return root;
        }
    }
}
