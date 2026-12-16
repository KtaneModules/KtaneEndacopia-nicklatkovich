using UnityEngine;

public class CellComponent : MonoBehaviour {
	private const float TEXTURE_OFFSET_Y = 4f / 5f;
	private static readonly Color32 BACKGROUND_COLOR = new Color32(0, 46, 1, 255);

	public Renderer Renderer;
	public KMHighlightable Highlightable;
	public KMSelectable Selectable;

	public bool Active { get { return _active; } set { UpdateActivity(value); } } private bool _active;
	public int Value { get { return _value; } set { UpdateValue(value); } } private int _value;

	protected void Start() {
		Selectable.OnHighlight += () => { Renderer.material.SetColor("_BorderColor", Color.red); };
		Selectable.OnHighlightEnded += () => { Renderer.material.SetColor("_BorderColor", BACKGROUND_COLOR); };
	}

	private void UpdateActivity(bool newValue) {
		_active = newValue;
		Renderer.gameObject.SetActive(_active);
		Highlightable.gameObject.SetActive(_active);
	}

	private void UpdateValue(int newValue) {
		_value = newValue;
		Renderer.material.SetTextureOffset("_MainTex", new Vector2(_value / 7f, TEXTURE_OFFSET_Y));
	}
}
