import { notifyError } from "../shared/notifications.js";
import { editPhoto } from "./edit-window.js";
import { clearFinalPhoto, showFinalPhoto } from "./final-photo.js";
import { readImageFile } from "./image-file.js";
import "./phone-mask.js";
import { PhotoError } from "./photo-error.js";
import { startWebcam, stopWebcam, takePicture } from "./webcam.js";

const container = $("#div-photo");

const actions = {
    "take-picture": async () => choosePhoto(await takePicture()),
    "choose-file": chooseFile,
    "discard-photo": clearFinalPhoto
};

let isRunning = false;

container.on("click", "button[data-action]", event => run(event.currentTarget));
container.on("change", "input[data-action]", event => run(event.currentTarget));
container.on("change", "[name=photo-source]", changeSource);

showSource();

async function run(element) {
    if (isRunning)
        return;

    isRunning = true;

    try {
        await actions[element.dataset.action](element);
    }
    catch (error) {
        if (!(error instanceof PhotoError))
            throw error;

        notifyError(error.message);
    }
    finally {
        isRunning = false;
    }
}

async function chooseFile(input) {
    const file = input.files[0];
    input.value = "";

    if (file !== undefined)
        await choosePhoto(await readImageFile(file));
}

async function choosePhoto(photo) {
    const editedPhoto = await editPhoto(photo);

    if (editedPhoto !== null)
        showFinalPhoto(editedPhoto);
}

function changeSource() {
    clearFinalPhoto();
    showSource();
}

function showSource() {
    const isWebcam = $("#radioWebcam").prop("checked");

    $("#div-source-webcam").prop("hidden", !isWebcam);
    $("#div-source-file").prop("hidden", isWebcam);

    if (isWebcam)
        startWebcam();
    else
        stopWebcam();
}
