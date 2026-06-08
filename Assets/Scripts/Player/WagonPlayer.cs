using UnityEngine;
using UnityEngine.InputSystem;

public class WagonPlayer : Wagon
{
	private WagonModule _nearbyWagon;
	private WagonModule _tailWagon;
	private InputAction _interactAction;

	public void Awake()
	{
		_interactAction = InputSystem.actions.FindAction( "Player/Interact" );
		_interactAction.performed += OnInteract;
	}

	private void OnEnable()
	{
		_interactAction?.Enable();
	}

	private void OnDisable()
	{
		_interactAction?.Disable();
		GameHud.SetAttachPromptVisible( false );
	}

	private void OnDestroy()
	{
		_interactAction.performed -= OnInteract;
		GameHud.SetAttachPromptVisible( false );
	}

	public void SetNearbyWagon(WagonModule wagon)
	{
		_nearbyWagon = wagon;
		GameHud.SetAttachPromptVisible( _nearbyWagon != null && !_nearbyWagon.IsAttached );

		Debug.Log( "Nearby wagon set" );
	}

	public void ClearNearbyWagon()
	{
		_nearbyWagon = null;
		GameHud.SetAttachPromptVisible( false );

		Debug.Log( "Nearby wagon cleared" );
	}

	private void OnInteract(InputAction.CallbackContext ctx)
	{
		if ( _nearbyWagon == null || _nearbyWagon.IsAttached ) return;

		Wagon tailWagon = _tailWagon != null ? _tailWagon : this;

		tailWagon.Connect( _nearbyWagon );

		_tailWagon = _nearbyWagon;
		_nearbyWagon = null;
		GameHud.SetAttachPromptVisible( false );
	}
}
