using TMPro;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>이미지가 들어갈 자리. 이미지가 없으면 임시 이미지 위에 넣어야 할 이미지의 이름을 보여준다.</summary>
    public class ImageSlot : MonoBehaviour
    {
        [SerializeField] SpriteRenderer image;
        [SerializeField] TMP_Text label;
        [SerializeField] Sprite placeholder;

        [Tooltip("켜져 있으면 자리를 꽉 채우고, 꺼져 있으면 이미지 전체가 보이게 맞춘다.")]
        [SerializeField] bool cover;

        [Tooltip("자리 밖으로 넘친 이미지를 잘라야 할 때만 연결한다.")]
        [SerializeField] SpriteMask mask;

        [SerializeField] Vector2 size;

        public SpriteRenderer Image => image;

        public void Show(Sprite sprite, string imageName)
        {
            image.sprite = sprite ? sprite : placeholder;
            label.text = imageName;
            label.enabled = !sprite;
            Resize(size);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>자리는 그대로 두고 이미지만 옆으로 민다. 민 쪽 반대편에 빈틈이 생기지 않게 그만큼 키운다.</summary>
        public void Nudge(float x)
        {
            Resize(size);
            image.transform.localScale *= 1 + 2 * Mathf.Abs(x) / size.x;
            image.transform.localPosition = label.transform.localPosition = new Vector3(x, 0);
        }

        public void Resize(Vector2 newSize)
        {
            size = newSize;
            label.rectTransform.sizeDelta = size;
            if (mask) mask.transform.localScale = size / (Vector2)mask.sprite.bounds.size;

            var scale = size / (Vector2)image.sprite.bounds.size;
            // 임시 이미지는 비율과 상관없이 자리 전체를 표시한다.
            if (image.sprite != placeholder) scale = Vector2.one * (cover ? Mathf.Max(scale.x, scale.y) : Mathf.Min(scale.x, scale.y));
            image.transform.localScale = scale;
        }
    }
}
