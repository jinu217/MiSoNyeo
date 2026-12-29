using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiSoNyeo.Tests
{
    public class ImageSlotTests
    {
        Scene scene;
        Texture2D texture;
        Sprite sprite;

        [SetUp]
        public void SetUp()
        {
            scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Battle.unity");
            // 가로 4, 세로 2 크기의 이미지
            texture = new Texture2D(400, 200);
            sprite = Sprite.Create(texture, new Rect(0, 0, 400, 200), Vector2.one / 2, 100);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        // 배경은 자리를 꽉 채우게 맞춘다.
        [TestCase("Background", 2f)]
        public void Show_ReplacesPlaceholderAndKeepsAspect(string slotName, float expectedScale)
        {
            var slot = FindSlot(slotName);
            var image = slot.Image;
            var label = slot.GetComponentInChildren<TMP_Text>(true);
            slot.Resize(new Vector2(4, 4));

            slot.Show(null, "넣을 이미지");
            Assert.That((label.enabled, label.text), Is.EqualTo((true, "넣을 이미지")));
            Assert.That((Vector2)image.bounds.size, Is.EqualTo(new Vector2(4, 4)), "임시 이미지는 자리 전체를 표시한다");

            slot.Show(sprite, "넣을 이미지");
            Assert.That(label.enabled, Is.False);
            Assert.That(image.sprite, Is.EqualTo(sprite));
            Assert.That((Vector2)image.transform.localScale, Is.EqualTo(Vector2.one * expectedScale));
        }

        // 상반신 그림의 잘린 아래쪽이 보이면 캐릭터가 떠 보이므로 화면 밖까지 내려가야 한다.
        [Test]
        public void Standing_ImagesReachBelowScreen()
        {
            Camera view = null;
            foreach (var root in scene.GetRootGameObjects())
                if (!view) view = root.GetComponentInChildren<Camera>(true);
            var bottom = view.transform.position.y - view.orthographicSize;
            var config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset");

            void Check(string slotName, Sprite standing)
            {
                var slot = FindSlot(slotName);
                slot.Show(standing, "");
                Assert.That(slot.Image.bounds.min.y, Is.LessThan(bottom), standing.name);
            }

            Check("PlayerStanding", config.player.standingSprite);
            foreach (var enemy in config.stages) Check("EnemyStanding", enemy.standingSprite);
            foreach (var step in config.tutorial.steps) Check("EnemyStanding", config.tutorial.expressionSprites[(int)step.expression]);
        }

        // 판정으로 자리 너비가 바뀌어도 얼굴 크기는 그대로이고 기준점이 자리 가운데에 있어야 한다.
        [TestCase("EnemyFace", 5.2f)]
        [TestCase("EnemyFace", 14f)]
        [TestCase("PlayerFace", 5.2f)]
        [TestCase("PlayerFace", 14f)]
        public void Resize_KeepsFaceSizeAndCentersPivot(string slotName, float width)
        {
            var slot = FindSlot(slotName);
            slot.Resize(new Vector2(9.6f, 10.8f));
            slot.Show(sprite, "넣을 이미지");
            var faceSize = slot.Image.bounds.size;

            slot.Resize(new Vector2(width, 10.8f));

            Assert.That(slot.Image.bounds.size, Is.EqualTo(faceSize));
            Assert.That(slot.Image.transform.position, Is.EqualTo(slot.transform.position));
        }

        // 분할 화면의 배경은 한 장이므로 임시 이미지도 자리를 덮지 않아야 한다.
        [TestCase("EnemyFace")]
        [TestCase("PlayerFace")]
        public void Show_FacePlaceholderLeavesBackgroundVisible(string slotName)
        {
            var slot = FindSlot(slotName);
            slot.Resize(new Vector2(9.6f, 10.8f));
            slot.Show(null, "넣을 이미지");

            Assert.That(slot.Image.bounds.size.x, Is.LessThan(9.6f));
            Assert.That(slot.GetComponentsInChildren<SpriteRenderer>(true), Is.EqualTo(new[] { slot.Image }));
        }

        // 피격으로 얼굴이 밀릴 때도 크기는 그대로여야 한다.
        [TestCase(-0.6f)]
        [TestCase(0.6f)]
        public void Nudge_MovesFaceAndReturns(float x)
        {
            var slot = FindSlot("EnemyFace");
            slot.Resize(new Vector2(5.2f, 10.8f));
            slot.Show(sprite, "넣을 이미지");
            var bounds = slot.Image.bounds;

            slot.Nudge(x);
            Assert.That(slot.Image.bounds.center.x, Is.EqualTo(bounds.center.x + x).Within(0.001f));
            Assert.That(slot.Image.bounds.size, Is.EqualTo(bounds.size));

            slot.Nudge(0);
            Assert.That(slot.Image.bounds, Is.EqualTo(bounds));
        }

        // 기준점이 얼굴에 있으면 얼굴을 가운데로 옮기되 자리에 빈틈이 없어야 한다. 이미지는 8x4로 커지고 자리는 4x4다.
        [TestCase(0.5f, 0f)]
        [TestCase(0.4f, 0.8f)]
        [TestCase(0f, 2f)]
        [TestCase(1f, -2f)]
        public void Show_CentersPivotWithoutGap(float pivot, float expectedCenter)
        {
            var slot = FindSlot("FullScreen");
            var image = slot.Image;
            var focused = Sprite.Create(texture, new Rect(0, 0, 400, 200), new Vector2(pivot, 0.5f), 100);
            slot.Resize(new Vector2(4, 4));

            slot.Show(focused, "넣을 이미지");

            Assert.That(image.bounds.center.x - slot.transform.position.x, Is.EqualTo(expectedCenter).Within(0.001f));
            Object.DestroyImmediate(focused);
        }

        // 조각을 맞추면 원래 이미지가 화면에 그대로 보여야 한다. 이미지는 가로 4, 세로 2이고 자리에 맞춰 2배로 커진다.
        [TestCase(0.5f, 0f)]
        [TestCase(0f, 0.5f)]
        public void GlassShatter_PiecesCoverImageExactly(float pivot, float imageCenter)
        {
            Object.DestroyImmediate(sprite);
            sprite = Sprite.Create(texture, new Rect(0, 0, 400, 200), new Vector2(pivot, 0.5f), 100);
            var size = new Vector2(7, 4);
            var slot = FindSlot("FullScreen");
            slot.Resize(size);
            slot.Show(sprite, "넣을 이미지");
            GlassShatter glass = null;
            foreach (var root in scene.GetRootGameObjects())
                if (!glass) glass = root.GetComponentInChildren<GlassShatter>(true);

            glass.Build(slot.Image, size);

            var area = 0f;
            var pieces = glass.GetComponentsInChildren<MeshFilter>(true);
            foreach (var piece in pieces)
            {
                var mesh = piece.sharedMesh;
                var vertices = mesh.vertices;
                for (var i = 0; i < mesh.triangles.Length; i += 3)
                {
                    Vector3 a = vertices[mesh.triangles[i]], b = vertices[mesh.triangles[i + 1]], c = vertices[mesh.triangles[i + 2]];
                    area += Vector3.Cross(b - a, c - a).magnitude / 2;
                }
                for (var i = 0; i < vertices.Length; i++)
                {
                    var position = piece.transform.localPosition + vertices[i];
                    Assert.That(mesh.uv[i].x, Is.EqualTo((position.x - imageCenter) / 8 + 0.5f).Within(0.001f));
                    Assert.That(mesh.uv[i].y, Is.EqualTo(position.y / 4 + 0.5f).Within(0.001f));
                    Assert.That(Mathf.Abs(position.x), Is.LessThanOrEqualTo(size.x / 2 + 0.001f));
                    Assert.That(Mathf.Abs(position.y), Is.LessThanOrEqualTo(size.y / 2 + 0.001f));
                }
                Object.DestroyImmediate(mesh);
            }
            Assert.That(area, Is.EqualTo(size.x * size.y).Within(0.01f));
        }

        [TestCase("Battle")]
        [TestCase("Title")]
        public void Scene_HasAllReferences(string sceneName)
        {
            EditorSceneManager.ClosePreviewScene(scene);
            scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{sceneName}.unity");
            foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component is not (BattleScreen or ImageSlot or QuillPointer or SoundPlayer or SplitSpark or GlassShatter or FocusLines or TitleScreen or VolumePanel)) continue;

                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    // 마스크는 분할 화면에서만 쓴다.
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.name == "dialogue" && sceneName == "Title") continue;
                    if (property.name == "mask" && component.name is not ("EnemyFace" or "PlayerFace")) continue;
                    Assert.That(property.objectReferenceValue, Is.Not.Null, $"{component.name}.{property.propertyPath}");
                }
            }
        }

        [Test]
        public void ExpressionButtons_AreInExpressionOrder()
        {
            BattleScreen screen = null;
            foreach (var root in scene.GetRootGameObjects())
                if (!screen) screen = root.GetComponentInChildren<BattleScreen>(true);
            var buttons = new SerializedObject(screen).FindProperty("expressionButtons");
            var names = new[] { "Smile", "Anger", "Sneer", "Grief", "Neutral" };

            Assert.That(buttons.arraySize, Is.EqualTo(names.Length));
            for (var i = 0; i < names.Length; i++)
            {
                var button = (Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(button.transition, Is.EqualTo(Selectable.Transition.SpriteSwap));
                Assert.That(button.image.sprite.name, Is.EqualTo(names[i] + "Normal"));
                Assert.That(button.spriteState.highlightedSprite.name, Is.EqualTo(names[i] + "Hover"));
                Assert.That(button.spriteState.pressedSprite.name, Is.EqualTo(names[i] + "Pressed"));
            }
        }

        [Test]
        public void Sounds_AreInDesignNumberOrder()
        {
            SoundPlayer player = null;
            foreach (var root in scene.GetRootGameObjects())
                if (!player) player = root.GetComponentInChildren<SoundPlayer>(true);
            var clips = new SerializedObject(player).FindProperty("clips");

            Assert.That(clips.arraySize, Is.EqualTo(System.Enum.GetValues(typeof(Sfx)).Length));
            for (var i = 0; i < clips.arraySize; i++)
                Assert.That(clips.GetArrayElementAtIndex(i).objectReferenceValue.name, Does.StartWith($"SFX_{i + 1:000}_"));

            var typing = (AudioSource)new SerializedObject(player).FindProperty("typing").objectReferenceValue;
            Assert.That(typing.clip.name, Does.StartWith("SFX_004_"));
        }

        // 에디터 메모리에는 플레이 중 추가된 글자가 남으므로 저장된 파일을 읽는다.
        [TestCase("Battle")]
        [TestCase("Title")]
        public void Font_HasAllTextCharacters(string sceneName)
        {
            EditorSceneManager.ClosePreviewScene(scene);
            scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{sceneName}.unity");
            var texts = "우세열세무승부상성 판정표정을 선택하세요피니시TURN 0123456789/%";
            foreach (var root in scene.GetRootGameObjects())
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                texts += text.text;

            foreach (var guid in AssetDatabase.FindAssets("t:CharacterData", new[] { "Assets/Data" }))
            {
                var property = new SerializedObject(AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid))).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.String) texts += property.stringValue;
            }

            var font = File.ReadAllText("Assets/Fonts/NotoSansKR-Medium SDF.asset");
            foreach (var character in texts)
                if (!char.IsControl(character))
                    Assert.That(font, Does.Contain($"m_Unicode: {(int)character}\n"), $"글꼴에 없는 글자: {character}");
        }

        ImageSlot FindSlot(string slotName)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var slot in root.GetComponentsInChildren<ImageSlot>(true))
                if (slot.name == slotName) return slot;
            throw new AssertionException($"{slotName} 없음");
        }
    }
}
