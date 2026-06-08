using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{
	public static LevelLoader Instance { get; private set; }

	[SerializeField] private string initialLevelName = "Level_1";
	[SerializeField] private bool loadInitialLevelOnStart = true;

	private WagonPlayer _player;
	private Scene _bootstrapScene;
	private string _currentLevelName;
	private bool _isLoading;

	public bool IsLoading => _isLoading;
	public Scene BootstrapScene => _bootstrapScene.IsValid() ? _bootstrapScene : gameObject.scene;

	private void Awake()
	{
		if ( Instance != null && Instance != this )
		{
			Destroy( gameObject );
			return;
		}

		Instance = this;
		_bootstrapScene = gameObject.scene;

		if ( GetComponent<GameHud>() == null )
			gameObject.AddComponent<GameHud>();
	}

	private IEnumerator Start()
	{
		if ( loadInitialLevelOnStart && !string.IsNullOrWhiteSpace( initialLevelName ) )
			yield return LoadLevelRoutine( initialLevelName );
	}

	public void LoadLevel(string levelName)
	{
		if ( _isLoading )
		{
			Debug.LogWarning( $"Level load already in progress. Ignoring request for '{levelName}'." );
			return;
		}

		StartCoroutine( LoadLevelRoutine( levelName ) );
	}

	public void MoveToBootstrap(GameObject target)
	{
		if ( target == null ) return;

		Scene bootstrapScene = BootstrapScene;
		if ( !bootstrapScene.IsValid() || !bootstrapScene.isLoaded ) return;

		GameObject root = target.transform.root.gameObject;
		if ( root.scene != bootstrapScene )
			SceneManager.MoveGameObjectToScene( root, bootstrapScene );
	}

	private IEnumerator LoadLevelRoutine(string levelName)
	{
		if ( string.IsNullOrWhiteSpace( levelName ) )
		{
			Debug.LogError( "Cannot load an empty level name." );
			yield break;
		}

		_isLoading = true;

		Scene targetScene = SceneManager.GetSceneByName( levelName );
		if ( !targetScene.isLoaded )
		{
			AsyncOperation loadOperation = SceneManager.LoadSceneAsync( levelName, LoadSceneMode.Additive );
			if ( loadOperation == null )
			{
				Debug.LogError( $"Failed to start loading level '{levelName}'. Is it added to Build Settings?" );
				_isLoading = false;
				yield break;
			}

			while ( !loadOperation.isDone )
				yield return null;

			targetScene = SceneManager.GetSceneByName( levelName );
		}

		if ( !targetScene.IsValid() || !targetScene.isLoaded )
		{
			Debug.LogError( $"Loaded level '{levelName}' is not a valid loaded scene." );
			_isLoading = false;
			yield break;
		}

		if ( !SceneManager.SetActiveScene( targetScene ) )
			Debug.LogWarning( $"Could not set '{levelName}' as active scene." );

		SpawnPoint spawnPoint = FindSpawnPoint( targetScene );
		if ( spawnPoint != null )
			TeleportPlayerTrain( spawnPoint.transform );
		else
			Debug.LogWarning( $"Level '{levelName}' does not contain a SpawnPoint." );

		string previousLevelName = _currentLevelName;
		_currentLevelName = levelName;

		if ( !string.IsNullOrEmpty( previousLevelName ) && previousLevelName != levelName )
		{
			Scene previousScene = SceneManager.GetSceneByName( previousLevelName );
			if ( previousScene.IsValid() && previousScene.isLoaded )
			{
				AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync( previousScene );
				if ( unloadOperation != null )
				{
					while ( !unloadOperation.isDone )
						yield return null;
				}
			}
		}

		_isLoading = false;
	}

	private SpawnPoint FindSpawnPoint(Scene scene)
	{
		foreach ( GameObject root in scene.GetRootGameObjects() )
		{
			SpawnPoint spawnPoint = root.GetComponentInChildren<SpawnPoint>( true );
			if ( spawnPoint != null )
				return spawnPoint;
		}

		return null;
	}

	private void TeleportPlayerTrain(Transform spawnPoint)
	{
		_player ??= FindFirstObjectByType<WagonPlayer>();
		if ( _player == null )
		{
			Debug.LogError( "Cannot teleport player: no WagonPlayer found in the bootstrap scene." );
			return;
		}

		_player.transform.SetPositionAndRotation( spawnPoint.position, spawnPoint.rotation );
		ResetRigidbody( _player.GetComponent<Rigidbody>() );

		IReadOnlyList<Wagon> connectedWagons = _player.GetConnectedWagons();
		Wagon previousWagon = _player;
		const float spacing = 3f;

		foreach ( Wagon wagon in connectedWagons )
		{
			if ( wagon == null ) continue;

			Transform wagonTransform = wagon.transform;
			wagonTransform.SetPositionAndRotation(
				previousWagon.transform.position - previousWagon.transform.forward * spacing,
				previousWagon.transform.rotation );

			ResetRigidbody( wagon.GetComponent<Rigidbody>() );
			previousWagon = wagon;
		}

		Physics.SyncTransforms();
	}

	private void ResetRigidbody(Rigidbody rb)
	{
		if ( rb == null ) return;

		rb.linearVelocity = Vector3.zero;
		rb.angularVelocity = Vector3.zero;
	}
}
