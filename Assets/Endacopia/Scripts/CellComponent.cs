using System.Linq;
using UnityEngine;

public class CellComponent : MonoBehaviour {
	private const float TEXTURE_OFFSET_Y = 0.8f;
	private const float NOISE_MIN_DURATION = 0.1f; // seconds
	private const string TEXTURE_ID = "_MainTex";
	private const string NOISE_SEED_ID = "_NoiseSeed";
	private static readonly Color32 BACKGROUND_COLOR = new Color32(0, 46, 1, 255);

	public Renderer Renderer;
	public KMHighlightable Highlightable;
	public KMSelectable Selectable;

	public bool Active { get { return _active; } set { UpdateActivity(value); } }
	private bool _active;
	public int Value { get { return _value; } set { UpdateValue(value); } }
	private int _value;

	private bool Noise = false;
	private float NoiseStartedAt = -1;

	protected void Start() {
		Selectable.OnHighlight += () => { Renderer.material.SetColor("_BorderColor", Color.red); };
		Selectable.OnHighlightEnded += () => { Renderer.material.SetColor("_BorderColor", BACKGROUND_COLOR); };
	}

	protected void Update() {
		float time = Time.time;
		if (NoiseStartedAt >= 0) {
			if (!Noise && time - NoiseStartedAt > NOISE_MIN_DURATION) {
				Renderer.material.SetFloat(NOISE_SEED_ID, -1f);
				RenderSymbol();
				NoiseStartedAt = -1;
			} else UpdateNoise();
		}
	}

	public void StartNoise() {
		Noise = true;
		bool alreadyStarted = NoiseStartedAt >= 0;
		NoiseStartedAt = Time.time;
		if (!alreadyStarted) {
			UpdateNoise();
		}
	}

	public void FinishNoise() {
		Noise = false;
	}

	public void UpdateValue(int newValue, bool startNoise = false) {
		_value = newValue;
		if (startNoise) StartNoise();
		else if (NoiseStartedAt < 0) RenderSymbol();
	}

	private void RenderSymbol() {
		Renderer.material.SetTextureOffset(TEXTURE_ID, new Vector2(_value / 7f, TEXTURE_OFFSET_Y));
	}

	private void UpdateActivity(bool newValue) {
		_active = newValue;
		Renderer.gameObject.SetActive(_active);
		// Highlightable.gameObject.SetActive(_active);
	}

	private void UpdateNoise() {
		Renderer.material.SetFloat(NOISE_SEED_ID, Random.value + 1f);
	}
}
