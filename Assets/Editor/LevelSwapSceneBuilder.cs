using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelSwapSceneBuilder
{
	private const string ScenesPath = "Assets/Scenes";
	private const string MainScenePath = "Assets/Scenes/MainScene.unity";
	private const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";
	private const string Level1ScenePath = "Assets/Scenes/Level_1.unity";
	private const string FightScenePath = "Assets/Scenes/FightScene.unity";
	private const string PlayerPrefabPath = "Assets/Prefabs/WagonPlayer.prefab";

	[MenuItem( "Tools/JustToy/Rebuild Level Swap Scenes" )]
	public static void RebuildLevelSwapScenes()
	{
		Directory.CreateDirectory( ScenesPath );

		Vector3 playerPosition = BuildLevelOneFromMainScene();
		BuildBootstrapScene( playerPosition );
		BuildPlaceholderLevel( 2, "Level_3" );
		BuildPlaceholderLevel( 3, "Level_4" );
		BuildPlaceholderLevel( 4, "Level_1" );
		UpdateBuildSettings();

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
	}

	private static Vector3 BuildLevelOneFromMainScene()
	{
		Scene scene = EditorSceneManager.OpenScene( MainScenePath, OpenSceneMode.Single );
		WagonPlayer player = Object.FindFirstObjectByType<WagonPlayer>();
		Vector3 playerPosition = player != null ? player.transform.position : new Vector3( 0f, 0.5f, 0f );
		Quaternion playerRotation = player != null ? player.transform.rotation : Quaternion.identity;

		if ( player != null )
			Object.DestroyImmediate( player.gameObject );

		SpawnPoint spawnPoint = CreateSpawnPoint( "PlayerSpawn", playerPosition, playerRotation );
		Transform enemySpawnPoint = CreateMarker( "EnemySpawn_1", new Vector3( -18f, 0.5f, 14f ), Quaternion.identity );
		Transform moduleSpawnPoint = CreateMarker( "EnemyModuleSpawn_1", new Vector3( -18f, 0.5f, 14f ), Quaternion.identity );
		CreateExitTrigger( "ExitToLevel_2", new Vector3( 18f, 1f, 0f ), "Level_2" );
		ConfigureLevel( Object.FindFirstObjectByType<Level>(), new[] { enemySpawnPoint }, new[] { moduleSpawnPoint } );

		EditorSceneManager.SaveScene( scene, Level1ScenePath );
		return spawnPoint.transform.position;
	}

	private static void BuildBootstrapScene(Vector3 playerPosition)
	{
		Scene scene = EditorSceneManager.NewScene( NewSceneSetup.EmptyScene, NewSceneMode.Single );
		GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>( PlayerPrefabPath );
		if ( playerPrefab == null )
			throw new FileNotFoundException( $"Missing player prefab at {PlayerPrefabPath}" );

		GameObject player = (GameObject)PrefabUtility.InstantiatePrefab( playerPrefab, scene );
		player.transform.SetPositionAndRotation( playerPosition, Quaternion.identity );

		GameObject loader = new GameObject( "LevelLoader" );
		SceneManager.MoveGameObjectToScene( loader, scene );
		LevelLoader levelLoader = loader.AddComponent<LevelLoader>();
		SerializedObject serializedLoader = new SerializedObject( levelLoader );
		serializedLoader.FindProperty( "initialLevelName" ).stringValue = "Level_1";
		serializedLoader.FindProperty( "loadInitialLevelOnStart" ).boolValue = true;
		serializedLoader.ApplyModifiedPropertiesWithoutUndo();

		EditorSceneManager.SaveScene( scene, BootstrapScenePath );
	}

	private static void BuildPlaceholderLevel(int levelNumber, string nextLevelName)
	{
		Scene scene = EditorSceneManager.NewScene( NewSceneSetup.EmptyScene, NewSceneMode.Single );

		GameObject light = new GameObject( "Directional Light" );
		SceneManager.MoveGameObjectToScene( light, scene );
		light.transform.rotation = Quaternion.Euler( 50f, -30f, 0f );
		Light lightComponent = light.AddComponent<Light>();
		lightComponent.type = LightType.Directional;
		lightComponent.intensity = 1f;

		GameObject floor = GameObject.CreatePrimitive( PrimitiveType.Plane );
		floor.name = $"Level_{levelNumber}_PlaceholderFloor";
		SceneManager.MoveGameObjectToScene( floor, scene );
		floor.transform.localScale = new Vector3( 2f, 1f, 2f );

		GameObject level = new GameObject( "Level" );
		SceneManager.MoveGameObjectToScene( level, scene );
		Level levelComponent = level.AddComponent<Level>();
		SerializedObject serializedLevel = new SerializedObject( levelComponent );
		serializedLevel.FindProperty( "spawnOnStart" ).boolValue = false;
		serializedLevel.ApplyModifiedPropertiesWithoutUndo();

		CreateSpawnPoint( "PlayerSpawn", new Vector3( 0f, 0.5f, 0f ), Quaternion.identity );
		CreateExitTrigger( $"ExitTo{nextLevelName}", new Vector3( 8f, 1f, 0f ), nextLevelName );

		EditorSceneManager.SaveScene( scene, $"{ScenesPath}/Level_{levelNumber}.unity" );
	}

	private static SpawnPoint CreateSpawnPoint(string name, Vector3 position, Quaternion rotation)
	{
		GameObject gameObject = new GameObject( name );
		SceneManager.MoveGameObjectToScene( gameObject, SceneManager.GetActiveScene() );
		gameObject.transform.SetPositionAndRotation( position, rotation );
		return gameObject.AddComponent<SpawnPoint>();
	}

	private static Transform CreateMarker(string name, Vector3 position, Quaternion rotation)
	{
		GameObject gameObject = new GameObject( name );
		SceneManager.MoveGameObjectToScene( gameObject, SceneManager.GetActiveScene() );
		gameObject.transform.SetPositionAndRotation( position, rotation );
		return gameObject.transform;
	}

	private static void CreateExitTrigger(string name, Vector3 position, string nextLevelName)
	{
		GameObject gameObject = new GameObject( name );
		SceneManager.MoveGameObjectToScene( gameObject, SceneManager.GetActiveScene() );
		gameObject.transform.position = position;
		gameObject.transform.localScale = new Vector3( 5f, 2f, 5f );

		BoxCollider collider = gameObject.AddComponent<BoxCollider>();
		collider.isTrigger = true;

		LevelExitTrigger trigger = gameObject.AddComponent<LevelExitTrigger>();
		SerializedObject serializedTrigger = new SerializedObject( trigger );
		serializedTrigger.FindProperty( "nextLevelName" ).stringValue = nextLevelName;
		serializedTrigger.FindProperty( "dwellTime" ).floatValue = 3f;
		serializedTrigger.FindProperty( "requireNoAggro" ).boolValue = true;
		serializedTrigger.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void ConfigureLevel(Level level, Transform[] enemySpawnPoints, Transform[] moduleSpawnPoints)
	{
		if ( level == null ) return;

		SerializedObject serializedLevel = new SerializedObject( level );
		SetTransformArray( serializedLevel.FindProperty( "enemySpawnPoints" ), enemySpawnPoints );
		SetTransformArray( serializedLevel.FindProperty( "moduleSpawnPoints" ), moduleSpawnPoints );
		serializedLevel.FindProperty( "spawnOnStart" ).boolValue = true;
		serializedLevel.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void SetTransformArray(SerializedProperty property, Transform[] transforms)
	{
		property.arraySize = transforms.Length;
		for ( int i = 0; i < transforms.Length; i++ )
			property.GetArrayElementAtIndex( i ).objectReferenceValue = transforms[i];
	}

	private static void UpdateBuildSettings()
	{
		EditorBuildSettings.scenes = new[]
		{
			new EditorBuildSettingsScene( BootstrapScenePath, true ),
			new EditorBuildSettingsScene( Level1ScenePath, true ),
			new EditorBuildSettingsScene( "Assets/Scenes/Level_2.unity", true ),
			new EditorBuildSettingsScene( "Assets/Scenes/Level_3.unity", true ),
			new EditorBuildSettingsScene( "Assets/Scenes/Level_4.unity", true ),
			new EditorBuildSettingsScene( FightScenePath, true ),
		};
	}
}
