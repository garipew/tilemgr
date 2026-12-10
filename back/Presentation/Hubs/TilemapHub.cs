using Microsoft.AspNetCore.SignalR;
using Tilemgr.Application;
using Tilemgr.Presentation.DTO;

namespace Tilemgr.Presentation.Hubs;

/// <summary>
/// Realtime tile editing. Replaces the legacy WebSocket handler: joining sends the
/// current tilemap state to the caller, and updates are broadcast to everyone editing
/// the same tilemap, including the sender.
/// </summary>
public class TilemapHub(
	GetTilemapApplication getTilemap,
	UpdateTileApplication updateTile) : Hub<ITilemapClient>
{
	private const string TilemapIdItem = "tilemapId";

	public async Task JoinTilemap(int id)
	{
		var tilemap = await getTilemap.GetById(id);

		if (tilemap is null)
		{
			throw new HubException($"Tilemap {id} does not exist.");
		}

		// A connection edits one tilemap at a time, so drop any previous membership.
		if (Context.Items.TryGetValue(TilemapIdItem, out var previous) && previous is int previousId && previousId != id)
		{
			await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(previousId));
		}

		await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(id));
		Context.Items[TilemapIdItem] = id;

		await Clients.Caller.TilemapState(TilemapResponse.From(tilemap));
	}

	public async Task UpdateTile(int x, int y, byte tile)
	{
		if (!Context.Items.TryGetValue(TilemapIdItem, out var current) || current is not int id)
		{
			throw new HubException("Join a tilemap before updating tiles.");
		}

		if (!await updateTile.UpdateTile(id, x, y, tile))
		{
			return;
		}

		await Clients.Group(GroupName(id)).TileUpdated(x, y, tile);
	}

	private static string GroupName(int id) => $"tilemap:{id}";
}
