using UnityEngine;
using UnityEngine.SceneManagement;

public class Level : MonoBehaviour
{
	[SerializeField] private GameObject enemyPrefab;
	[SerializeField] private GameObject modulePrefab;
	[SerializeField] private Transform[] enemySpawnPoints;
	[SerializeField] private Transform[] moduleSpawnPoints;
	[SerializeField] private bool spawnOnStart = true;

	private void Start()
	{
		if ( spawnOnStart )
			SpawnEnemies();
	}

	public void SpawnEnemies()
	{
		if ( enemyPrefab == null || modulePrefab == null )
		{
			Debug.LogWarning( "Level cannot spawn enemies: enemyPrefab or modulePrefab is missing." );
			return;
		}

		if ( enemySpawnPoints == null || enemySpawnPoints.Length == 0 )
		{
			Debug.LogWarning( "Level has no enemy spawn points." );
			return;
		}

		for ( int i = 0; i < enemySpawnPoints.Length; i++ )
		{
			Transform enemySpawnPoint = enemySpawnPoints[i];
			if ( enemySpawnPoint == null ) continue;

			Transform moduleSpawnPoint = GetModuleSpawnPoint( i, enemySpawnPoint );
			SpawnEnemyPair( enemySpawnPoint, moduleSpawnPoint );
		}
	}

	private Transform GetModuleSpawnPoint(int index, Transform fallback)
	{
		if ( moduleSpawnPoints != null && index < moduleSpawnPoints.Length && moduleSpawnPoints[index] != null )
			return moduleSpawnPoints[index];

		return fallback;
	}

	private void SpawnEnemyPair(Transform enemySpawnPoint, Transform moduleSpawnPoint)
	{
		GameObject enemy = Instantiate( enemyPrefab, enemySpawnPoint.position, enemySpawnPoint.rotation );
		GameObject module = Instantiate( modulePrefab, moduleSpawnPoint.position, moduleSpawnPoint.rotation );
		Scene levelScene = gameObject.scene;

		if ( levelScene.IsValid() && levelScene.isLoaded )
		{
			SceneManager.MoveGameObjectToScene( enemy, levelScene );
			SceneManager.MoveGameObjectToScene( module, levelScene );
		}

		WagonEnemy master = enemy.GetComponent<WagonEnemy>();
		WagonModule slave = module.GetComponent<WagonModule>();

		if ( master == null || slave == null )
		{
			Debug.LogWarning( "Spawned enemy pair is missing WagonEnemy or WagonModule component." );
			return;
		}

		master.Connect( slave );

		Debug.Log( "Enemy spawned" );
	}
}