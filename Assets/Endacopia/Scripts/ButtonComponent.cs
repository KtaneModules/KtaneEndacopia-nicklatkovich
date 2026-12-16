using UnityEngine;

public class ButtonComponent : MonoBehaviour {
	private static readonly Color32 BorderInnerColor = new Color32(3, 254, 12, 255);
	private static readonly Color32 BorderOuterColor = new Color32(0, 91, 5, 255);
	private static readonly Color32 BorderInnerColorHighlight = Color.red;
	private static readonly Color32 BorderOuterColorHighlight = new Color32(128, 45, 2, 255);

	public Renderer Renderer;
	public KMSelectable Selectable;

	protected void Start() {
		Selectable.OnHighlight += () => {
			Renderer.material.SetColor("_BorderInnerColor", BorderInnerColorHighlight);
			Renderer.material.SetColor("_BorderOuterColor", BorderOuterColorHighlight);
		};
		Selectable.OnHighlightEnded += () => {
			Renderer.material.SetColor("_BorderInnerColor", BorderInnerColor);
			Renderer.material.SetColor("_BorderOuterColor", BorderOuterColor);
		};
	}
}
