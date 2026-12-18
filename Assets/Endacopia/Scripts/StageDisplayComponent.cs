using UnityEngine;

public class StageDisplayComponent : MonoBehaviour {
	private const string TEXTURE_ID = "_MainTex";

	public Renderer SolvedStagesCountRenderer;
	public Renderer SlashRenderer;
	public Renderer TotalStagesCountRenderer;

	protected void Start() {
		SlashRenderer.material.SetTextureOffset(TEXTURE_ID, new Vector2(4f / 7, 1f / 5));
		TotalStagesCountRenderer.material.SetTextureOffset(TEXTURE_ID, new Vector2(4f / 7, 0));
	}

	public void SetCompletedStagesCount(int completedStagesCount) {
		SolvedStagesCountRenderer.material.SetTextureOffset(TEXTURE_ID, new Vector2(completedStagesCount / 7f, 0));
	}
}
