using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent( typeof( Collider ) )]
public class LevelExitTrigger : MonoBehaviour
{
	[SerializeField] private string nextLevelName = "Level_2";
	[SerializeField] private float dwellTime = 3f;
	[SerializeField] private bool requireNoAggro = true;
	[SerializeField] private bool createDefaultVisual = true;
	[SerializeField] private Color visualColor = new Color( 0.05f, 0.75f, 1f, 0.28f );

	private WagonPlayer _player;
	private float _timer;
	private Renderer _visualRenderer;

	private void Awake()
	{
		Collider trigger = GetComponent<Collider>();
		trigger.isTrigger = true;

		if ( createDefaultVisual )
			CreateDefaultVisual( trigger );
	}

	private void Update()
	{
		if ( _player == null ) return;
		if ( LevelLoader.Instance == null || LevelLoader.Instance.IsLoading ) return;

		if ( requireNoAggro && HasAggroEnemyInActiveScene() )
		{
			_timer = 0f;
			SetVisualPlayerInside( false );
			GameHud.ShowLevelTransitionProgress( 0f, nextLevelName, true );
			return;
		}

		_timer += Time.deltaTime;
		float progress = dwellTime <= 0f ? 1f : _timer / dwellTime;
		SetVisualPlayerInside( true );
		GameHud.ShowLevelTransitionProgress( progress, nextLevelName, false );

		if ( _timer < dwellTime ) return;

		_timer = 0f;
		_player = null;
		SetVisualPlayerInside( false );
		LevelLoader.Instance.LoadLevel( nextLevelName );
	}

	private void OnTriggerEnter(Collider other)
	{
		if ( other.TryGetComponent<WagonPlayer>( out var player ) )
		{
			_player = player;
			_timer = 0f;
			SetVisualPlayerInside( true );
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if ( other.TryGetComponent<WagonPlayer>( out var player ) && player == _player )
		{
			_player = null;
			_timer = 0f;
			SetVisualPlayerInside( false );
		}
	}

	private bool HasAggroEnemyInActiveScene()
	{
		Scene activeScene = SceneManager.GetActiveScene();
		if ( !activeScene.IsValid() || !activeScene.isLoaded ) return false;

		foreach ( GameObject root in activeScene.GetRootGameObjects() )
		{
			foreach ( WagonEnemy enemy in root.GetComponentsInChildren<WagonEnemy>() )
			{
				if ( enemy.IsAggro )
					return true;
			}
		}

		return false;
	}

	private void CreateDefaultVisual(Collider trigger)
	{
		GameObject visual = GameObject.CreatePrimitive( PrimitiveType.Cylinder );
		visual.name = "ExitZoneVisual";
		visual.transform.SetParent( transform, false );
		visual.transform.localPosition = GetColliderCenter( trigger );
		visual.transform.localScale = GetCylinderLocalScale( trigger );

		Collider visualCollider = visual.GetComponent<Collider>();
		if ( visualCollider != null )
			Destroy( visualCollider );

		_visualRenderer = visual.GetComponent<Renderer>();
		_visualRenderer.material = CreateTransparentMaterial( visualColor );
	}

	private Vector3 GetColliderCenter(Collider trigger)
	{
		return trigger switch
		{
			BoxCollider box => box.center,
			SphereCollider sphere => sphere.center,
			CapsuleCollider capsule => capsule.center,
			_ => Vector3.zero
		};
	}

	private Vector3 GetCylinderLocalScale(Collider trigger)
	{
		return trigger switch
		{
			BoxCollider box => new Vector3( box.size.x, box.size.y * 0.5f, box.size.z ),
			SphereCollider sphere => new Vector3( sphere.radius * 2f, sphere.radius, sphere.radius * 2f ),
			CapsuleCollider capsule => new Vector3( capsule.radius * 2f, capsule.height * 0.5f, capsule.radius * 2f ),
			_ => Vector3.one * 3f
		};
	}

	private Material CreateTransparentMaterial(Color color)
	{
		Shader shader = Shader.Find( "Universal Render Pipeline/Unlit" );
		if ( shader == null ) shader = Shader.Find( "Unlit/Transparent" );
		if ( shader == null ) shader = Shader.Find( "Sprites/Default" );

		Material material = new Material( shader )
		{
			color = color,
			renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent
		};

		material.SetOverrideTag( "RenderType", "Transparent" );
		if ( material.HasProperty( "_BaseColor" ) ) material.SetColor( "_BaseColor", color );
		if ( material.HasProperty( "_Surface" ) ) material.SetFloat( "_Surface", 1f );
		if ( material.HasProperty( "_Blend" ) ) material.SetFloat( "_Blend", 0f );
		if ( material.HasProperty( "_SrcBlend" ) ) material.SetFloat( "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha );
		if ( material.HasProperty( "_DstBlend" ) ) material.SetFloat( "_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha );
		if ( material.HasProperty( "_ZWrite" ) ) material.SetFloat( "_ZWrite", 0f );
		material.EnableKeyword( "_SURFACE_TYPE_TRANSPARENT" );
		material.EnableKeyword( "_ALPHABLEND_ON" );

		return material;
	}

	private void SetVisualPlayerInside(bool playerInside)
	{
		if ( _visualRenderer == null ) return;

		Color color = visualColor;
		if ( playerInside )
		{
			color = new Color( 0.2f, 1f, 0.45f, 0.38f );
		}

		_visualRenderer.material.color = color;
		if ( _visualRenderer.material.HasProperty( "_BaseColor" ) )
			_visualRenderer.material.SetColor( "_BaseColor", color );
	}
}
