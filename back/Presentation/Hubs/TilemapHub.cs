using Microsoft.AspNetCore.SignalR;
using Tilemgr.Application;
using Tilemgr.Presentation.DTO;
using Tilemgr.Presentation.Errors;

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
			throw new HubException(
				$"{ApiErrorCodes.TilemapNotFound}: Tilemap {id} does not exist.");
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
			throw new HubException(
				$"{ApiErrorCodes.NotJoined}: Join a tilemap before updating tiles.");
		}

		var result = await updateTile.UpdateTile(id, x, y, tile);

		if (!result.Success)
		{
			// A bad tile edit is not fatal to the connection: tell the caller so it can
			// revert its optimistic update, and leave the rest of the map untouched.
			var (code, detail) = result.Error switch
			{
				UpdateTileError.TilemapNotFound => (
					ApiErrorCodes.TilemapNotFound,
					$"Tilemap {id} does not exist."),
				UpdateTileError.OutOfBounds => (
					ApiErrorCodes.TileOutOfBounds,
					$"Tile ({x}, {y}) is outside the map."),
				_ => (
					ApiErrorCodes.TileIndexOutOfRange,
					$"Tile index {tile} is larger than the tileset."),
			};

			await Clients.Caller.TileUpdateRejected(code, x, y, detail);
			return;
		}

		await Clients.Group(GroupName(id)).TileUpdated(x, y, tile);
	}

	private static string GroupName(int id) => $"tilemap:{id}";
}
