const PACKS = {
	meadow: {
		image: "/tilesets/meadow.png",
		tileWidth: 16,
		tileHeight: 16,
		name: "Meadow",
	},
	dungeon: {
		image: "/tilesets/dungeon.png",
		tileWidth: 16,
		tileHeight: 16,
		name: "Dungeon",
	},
	space: {
		image: "/tilesets/space.png",
		tileWidth: 16,
		tileHeight: 16,
		name: "Space Station",
	},
};

const CUSTOM_NAME = "Custom Tilemap";

const form = document.getElementById("tilemap-form");
const titleInput = document.getElementById("tilemap-title");
const customFields = document.getElementById("custom-fields");
const errorBox = document.getElementById("form-error");
const submitButton = document.getElementById("submit-btn");
const radios = document.querySelectorAll('input[name="starter"]');

let suggestedName = titleInput.value;
let submitting = false;

function getStarter() {
	const selected = document.querySelector('input[name="starter"]:checked');
	return selected == null ? "meadow" : selected.value;
}

function showError(message) {
	errorBox.textContent = message;
	errorBox.hidden = false;
}

function clearError() {
	errorBox.textContent = "";
	errorBox.hidden = true;
}

function setSubmitting(value) {
	submitting = value;
	submitButton.disabled = value;
	submitButton.textContent = value ? "Creating…" : "Create tilemap";
	form.setAttribute("aria-busy", value ? "true" : "false");
}

function updateStarter() {
	const starter = getStarter();
	const pack = PACKS[starter];
	const custom = pack == null;

	for(const radio of radios) {
		radio.closest(".pack").classList.toggle("selected", radio.checked);
	}

	customFields.hidden = !custom;
	customFields.disabled = !custom;

	const nextName = pack == null ? CUSTOM_NAME : pack.name;
	if(titleInput.value.trim() === "" || titleInput.value === suggestedName) {
		titleInput.value = nextName;
	}
	suggestedName = nextName;

	clearError();
}

async function readProblem(response) {
	const text = await response.text();
	let problem = null;

	try {
		problem = JSON.parse(text);
	} catch {
		return text.trim() || `The request failed (${response.status}).`;
	}

	if(problem.errors != null) {
		for(const value of Object.values(problem.errors)) {
			if(Array.isArray(value) && value.length > 0) {
				return value[0];
			}
		}
	}

	return problem.detail || problem.title || `The request failed (${response.status}).`;
}

async function createTilemap(event) {
	event.preventDefault();
	if(submitting) {
		return;
	}
	clearError();

	titleInput.value = titleInput.value.trim();
	if(!form.reportValidity()) {
		return;
	}

	const starter = getStarter();
	const pack = PACKS[starter];
	const data = new FormData(form);

	setSubmitting(true);

	try {
		if(pack != null) {
			const imageResponse = await fetch(pack.image);
			if(!imageResponse.ok) {
				throw new Error("Could not load the starter tileset.");
			}
			const blob = await imageResponse.blob();
			data.append("tileset", new File([blob], `${starter}.png`, { type: "image/png" }));
			data.set("tileWidth", String(pack.tileWidth));
			data.set("tileHeight", String(pack.tileHeight));
		}

		const response = await fetch(apiUrl("/tilemaps"), {
			method: "POST",
			body: data,
		});

		if(!response.ok) {
			throw new Error(await readProblem(response));
		}

		const tilemap = await response.json();
		window.location.assign(`/tilemaps/${tilemap.id}`);
	} catch(error) {
		setSubmitting(false);
		showError(error.message || "The tilemap could not be created.");
	}
}

for(const radio of radios) {
	radio.addEventListener("change", updateStarter);
}

titleInput.addEventListener("input", clearError);
form.addEventListener("submit", createTilemap);

updateStarter();
