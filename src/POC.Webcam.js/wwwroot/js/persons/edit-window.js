import { convertToGrayscale, decreaseBrightness, increaseBrightness, rotateLeft, rotateRight } from "./image-editor.js";

const element = $("#modalImageCustomization");
const image = $("#bodyModalImageCustomization img");

const edits = {
    "rotate-right": rotateRight,
    "rotate-left": rotateLeft,
    "increase-brightness": increaseBrightness,
    "decrease-brightness": decreaseBrightness,
    "grayscale": convertToGrayscale,
    "undo": () => originalPhoto
};

let originalPhoto;
let editedPhoto;
let isConfirmed;
let queue;

element.on("click", "[data-edit]", event => enqueue(async () => show(await edits[event.currentTarget.dataset.edit](editedPhoto))));
element.on("click", "[data-confirm]", () => enqueue(confirm));

export async function editPhoto(photo) {
    originalPhoto = photo;
    isConfirmed = false;
    show(photo);

    queue = waitFor("shown.bs.modal");
    const hidden = waitFor("hidden.bs.modal");
    getModal().show();

    await hidden;
    await queue;

    return isConfirmed ? editedPhoto : null;
}

function enqueue(action) {
    queue = queue.then(action);
}

function confirm() {
    isConfirmed = true;
    getModal().hide();
}

function show(photo) {
    editedPhoto = photo;
    image.attr("src", photo);
}

function getModal() {
    return bootstrap.Modal.getOrCreateInstance(element[0]);
}

function waitFor(eventName) {
    return new Promise(resolve => element.one(eventName, resolve));
}
