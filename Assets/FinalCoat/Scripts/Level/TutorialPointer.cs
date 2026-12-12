using UnityEngine;

namespace FinalCoat{
    public class TutorialPointer : MonoBehaviour{
        public Transform target;
        public float height = 1.5f;
        public float bob = 0.25f;
        public float speed = 4f;
        SpriteRenderer[] renderers;
        Color[] colours;
        Vector3 baseScale;
        float alpha;
        void Awake(){
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            colours = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) colours[i] = renderers[i].color;
            baseScale = transform.localScale;
            Apply();
        }

        void LateUpdate(){
            alpha = Mathf.MoveTowards(alpha, target != null ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (target != null) transform.position = target.position + Vector3.up * (height + Mathf.Sin(Time.time * speed) * bob);
            transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * speed * 2f) * 0.06f);
            Apply();
        }

        void Apply(){
            for (int i = 0; i < renderers.Length; i++){
                var c = colours[i];
                c.a *= alpha;
                renderers[i].color = c;
            }
        }
    }
}
