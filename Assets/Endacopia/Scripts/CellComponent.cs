using System.Linq;
using UnityEngine;

public class CellComponent : MonoBehaviour {
	private const float TEXTURE_OFFSET_Y = 0.8f;
	private const float NOISE_TEXTURE_SCALE_X = 1f / 7;
	private const float NOISE_TEXTURE_OFFSET_X = 6 * NOISE_TEXTURE_SCALE_X;
	private const float NOISE_TEXTURE_OFFSET_Y = 0.2f;
	private const float NOISE_MIN_DURATION = 0.1f; // seconds
	private const string TEXTURE_ID = "_MainTex";
	private const string XOR_REGION_PARAM_ID = "_MainTexXorRegion";
	private static readonly Color32 BACKGROUND_COLOR = new Color32(0, 46, 1, 255);
	private static readonly Vector2[] NOISE_OFFSETS = Enumerable.Range(0, 5).Select(i => NoiseIndexToOffset(i)).ToArray();
	private static readonly Vector4[] NOISE_XOR_REGIONS = NOISE_OFFSETS.Select(offset => NoiseOffsetToXorRegionParam(offset)).ToArray();

	// 01 02 03 04 12 13 14 ~23~ ~24~ ~34~
	private readonly int[] NoiseIds = new int[] { 1, 2, 3, 4, 7, 8, 9 };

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
		NoiseIds.Shuffle();
		Debug.Log(NoiseIds.Join(","));
	}

	protected void Update() {
		float time = Time.time;
		if (NoiseStartedAt >= 0) {
			if (!Noise && time - NoiseStartedAt > NOISE_MIN_DURATION) {
				Renderer.material.SetVector(XOR_REGION_PARAM_ID, NOISE_XOR_REGIONS[0]);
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
		Highlightable.gameObject.SetActive(_active);
	}

	private void UpdateNoise() {
		int n = Time.frameCount;
		// int n = Mathf.FloorToInt(Time.time);
		int n1 = NoiseIds[n % NoiseIds.Length] / 5;
		int n2 = NoiseIds[n % NoiseIds.Length] % 5;
		Renderer.material.SetTextureOffset(TEXTURE_ID, NOISE_OFFSETS[n1]);
		Renderer.material.SetVector(XOR_REGION_PARAM_ID, NOISE_XOR_REGIONS[n2]);
	}

	// private statics

	private static Vector2 NoiseIndexToOffset(int noiseIndex) {
		return noiseIndex == 0 ? new Vector2(0, 0.8f) : new Vector2(NOISE_TEXTURE_OFFSET_X, NOISE_TEXTURE_OFFSET_Y * noiseIndex);
	}

	private static Vector4 NoiseOffsetToXorRegionParam(Vector2 noiseOffset) {
		return new Vector4(noiseOffset.x, noiseOffset.y, NOISE_TEXTURE_SCALE_X, NOISE_TEXTURE_OFFSET_Y);
	}

	private static Vector4 NoiseIndexToXorRegionParam(int noiseIndex) {
		return NoiseOffsetToXorRegionParam(NoiseIndexToOffset(noiseIndex));
	}
}
