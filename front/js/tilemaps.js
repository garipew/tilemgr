let total = 0;

const container = document.getElementById("container");

async function getTilemapList() {
	const response = await fetch(apiUrl("/tilemaps"));

	if(!response.ok) {
		throw new Error(`HTTP error! status: ${response.status}`);
	}

	return await response.json();
}

async function deleteTilemap(id) {
	const response = await fetch(apiUrl(`/tilemaps/${id}`), { method: "DELETE" });

	// A 404 means the tilemap is already gone, so removing it from the page is
	// still the right result.
	if(!response.ok && response.status !== 404) {
		throw new Error(`HTTP error! status: ${response.status}`);
	}

	document.getElementById(`tilemap-${id}`)?.remove();
	total--;
	displayEmpty();
}

function displayEmpty() {
	container.querySelectorAll(".empty").forEach((element) => element.remove());

	if(total !== 0) {
		return;
	}

	const emptyDiv = document.createElement("div");
	emptyDiv.classList.add("empty");

	const message = document.createElement("p");
	message.textContent = "No tilemaps yet.";

	const link = document.createElement("a");
	link.href = "/tilemaps/new";
	link.classList.add("btn");
	link.textContent = "Create your first tilemap";

	emptyDiv.appendChild(message);
	emptyDiv.appendChild(link);
	container.appendChild(emptyDiv);
}

function renderTilemap(tilemap) {
	const tilemapDiv = document.createElement("div");
	tilemapDiv.id = `tilemap-${tilemap.id}`;
	tilemapDiv.classList.add("tilemap", "card");

	const headerDiv = document.createElement("div");
	headerDiv.classList.add("header");

	const titleWrap = document.createElement("div");
	const titleLink = document.createElement("a");
	titleLink.href = `/tilemaps/${tilemap.id}`;
	const title = document.createElement("h3");
	title.textContent = tilemap.title;
	titleLink.appendChild(title);
	titleWrap.appendChild(titleLink);

	const actionsWrap = document.createElement("div");
	const deleteButton = document.createElement("button");
	deleteButton.type = "button";
	deleteButton.classList.add("btn");
	deleteButton.textContent = "Delete";
	deleteButton.addEventListener("click", () => {
		deleteTilemap(tilemap.id).catch((error) => {
			console.error(error);
			window.alert("The tilemap could not be deleted.");
		});
	});
	actionsWrap.appendChild(deleteButton);

	headerDiv.appendChild(titleWrap);
	headerDiv.appendChild(actionsWrap);

	const detailsDiv = document.createElement("div");
	detailsDiv.classList.add("details");
	detailsDiv.innerHTML = `<div>Tile size: ${tilemap.tileWidth} × ${tilemap.tileHeight} px</div>
					<div>Map size: ${tilemap.mapWidth} × ${tilemap.mapHeight} tiles</div>
					<div>Created: ${new Date(tilemap.createdAt).toDateString()}</div>`;

	tilemapDiv.appendChild(headerDiv);
	tilemapDiv.appendChild(detailsDiv);
	container.appendChild(tilemapDiv);
}

getTilemapList().then((list) => {
	total = list.length;
	displayEmpty();
	for(const tilemap of list) {
		renderTilemap(tilemap);
	}
}).catch((error) => {
	console.error(error);
	container.textContent = "The tilemaps could not be loaded.";
});
