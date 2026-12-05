const PACKS = {
	meadow: {
		image: "/tilesets/meadow.png",
		tileWid: 16,
		tileHei: 16,
		wid: 10,
		hei: 10,
		name: "Meadow",
	},
	dungeon: {
		image: "/tilesets/dungeon.png",
		tileWid: 16,
		tileHei: 16,
		wid: 10,
		hei: 10,
		name: "Dungeon",
	},
	space: {
		image: "/tilesets/space.png",
		tileWid: 16,
		tileHei: 16,
		wid: 12,
		hei: 10,
		name: "Space Station",
	},
};

const CUSTOM_NAME = "Custom Project";

const form = document.getElementById("project-form");
const nameInput = document.getElementById("project-name");
const customFields = document.getElementById("custom-fields");
const errorBox = document.getElementById("form-error");
const submitButton = document.getElementById("submit-btn");
const radios = document.querySelectorAll('input[name="starter"]');

let suggestedName = nameInput.value;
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
	submitButton.textContent = value ? "Creating…" : "Create project";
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
	if(nameInput.value.trim() === "" || nameInput.value === suggestedName) {
		nameInput.value = nextName;
	}
	suggestedName = nextName;

	clearError();
}

async function createProject(event) {
	event.preventDefault();
	if(submitting) {
		return;
	}
	clearError();

	nameInput.value = nameInput.value.trim();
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
			data.append("image", new File([blob], `${starter}.png`, { type: "image/png" }));
			data.set("t_wid", String(pack.tileWid));
			data.set("t_hei", String(pack.tileHei));
			data.set("wid", String(pack.wid));
			data.set("hei", String(pack.hei));
		}

		const response = await fetch(form.action, {
			method: "POST",
			body: data,
		});

		if(!response.ok) {
			const message = (await response.text()).trim();
			throw new Error(message || "The project could not be created.");
		}
		if(!response.redirected) {
			throw new Error("A project with that name already exists. Try a different name.");
		}

		window.location.assign(response.url);
	} catch(error) {
		setSubmitting(false);
		showError(error.message || "The project could not be created.");
	}
}

for(const radio of radios) {
	radio.addEventListener("change", updateStarter);
}

nameInput.addEventListener("input", clearError);
form.addEventListener("submit", createProject);

updateStarter();
