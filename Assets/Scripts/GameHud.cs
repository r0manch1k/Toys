using UnityEngine;

public class GameHud : MonoBehaviour
{
	private const float TransitionMessageTimeout = 0.25f;

	private static bool _attachPromptVisible;
	private static float _transitionProgress;
	private static bool _transitionBlocked;
	private static string _transitionTarget;
	private static float _lastTransitionMessageTime;

	private GUIStyle _labelStyle;
	private GUIStyle _smallLabelStyle;
	private GUIStyle _boxStyle;
	private Texture2D _progressTexture;
	private Texture2D _blockedTexture;
	private Texture2D _backgroundTexture;

	public static void SetAttachPromptVisible(bool visible)
	{
		_attachPromptVisible = visible;
	}

	public static void ShowLevelTransitionProgress(float progress, string targetLevelName, bool blocked)
	{
		_transitionProgress = Mathf.Clamp01( progress );
		_transitionTarget = targetLevelName;
		_transitionBlocked = blocked;
		_lastTransitionMessageTime = Time.unscaledTime;
	}

	private void OnGUI()
	{
		EnsureStyles();

		DrawAttachPrompt();
		DrawLevelTransitionProgress();
	}

	private void DrawAttachPrompt()
	{
		if ( !_attachPromptVisible ) return;

		const float width = 360f;
		const float height = 44f;
		Rect rect = new Rect( ( Screen.width - width ) * 0.5f, Screen.height - 110f, width, height );

		GUI.Box( rect, GUIContent.none, _boxStyle );
		GUI.Label( rect, "Press E to attach a wagon", _labelStyle );
	}

	private void DrawLevelTransitionProgress()
	{
		if ( Time.unscaledTime - _lastTransitionMessageTime > TransitionMessageTimeout ) return;

		const float width = 420f;
		const float height = 74f;
		Rect rect = new Rect( ( Screen.width - width ) * 0.5f, 42f, width, height );
		Rect barBackground = new Rect( rect.x + 22f, rect.y + 44f, rect.width - 44f, 14f );
		Rect barFill = new Rect( barBackground.x, barBackground.y, barBackground.width * _transitionProgress, barBackground.height );

		string target = string.IsNullOrWhiteSpace( _transitionTarget ) ? "next level" : _transitionTarget;
		string text = _transitionBlocked
			? "Exit blocked: enemy is aggro"
			: $"Entering {target}... {Mathf.CeilToInt( _transitionProgress * 100f )}%";

		GUI.Box( rect, GUIContent.none, _boxStyle );
		GUI.Label( new Rect( rect.x, rect.y + 12f, rect.width, 24f ), text, _smallLabelStyle );
		GUI.DrawTexture( barBackground, _backgroundTexture );
		GUI.DrawTexture( barFill, _transitionBlocked ? _blockedTexture : _progressTexture );
	}

	private void EnsureStyles()
	{
		_progressTexture ??= MakeTexture( new Color( 0.1f, 0.85f, 1f, 0.95f ) );
		_blockedTexture ??= MakeTexture( new Color( 1f, 0.25f, 0.18f, 0.95f ) );
		_backgroundTexture ??= MakeTexture( new Color( 0f, 0f, 0f, 0.45f ) );

		_labelStyle ??= new GUIStyle( GUI.skin.label )
		{
			alignment = TextAnchor.MiddleCenter,
			fontSize = 22,
			fontStyle = FontStyle.Bold,
			normal = { textColor = Color.white }
		};

		_smallLabelStyle ??= new GUIStyle( _labelStyle )
		{
			fontSize = 18
		};

		_boxStyle ??= new GUIStyle( GUI.skin.box )
		{
			normal = { background = _backgroundTexture }
		};
	}

	private Texture2D MakeTexture(Color color)
	{
		Texture2D texture = new Texture2D( 1, 1 );
		texture.SetPixel( 0, 0, color );
		texture.Apply();
		return texture;
	}
}
