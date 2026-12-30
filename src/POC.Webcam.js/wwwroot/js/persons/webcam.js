import { notifyError } from "../shared/notifications.js";
import { PhotoError } from "./photo-error.js";

const photoSize = 225;

let isActive = false;

Webcam.set({
    width: photoSize,
    height: photoSize,
    image_format: "png",
    enable_flash: false
});

Webcam.on("error", () => {
    if (isActive)
        notifyError("The webcam could not be accessed. Allow it in the browser, or choose a local photo.");
});

Webcam.on("live", () => {
    if (!isActive)
        Webcam.reset();
});

export function startWebcam() {
    isActive = true;
    Webcam.set({ dest_width: photoSize, dest_height: photoSize, crop_width: 0, crop_height: 0 });
    Webcam.attach("#divWebcam");
}

export function stopWebcam() {
    isActive = false;
    Webcam.reset();
}

export async function takePicture() {
    if (!Webcam.loaded)
        throw new PhotoError("The webcam is not available.");

    if (Webcam.video)
        cropToSquare(Webcam.video);

    return new Promise(resolve => Webcam.snap(resolve));
}

function cropToSquare({ videoWidth, videoHeight }) {
    const scale = photoSize / Math.min(videoWidth, videoHeight);

    Webcam.set({
        dest_width: Math.round(videoWidth * scale),
        dest_height: Math.round(videoHeight * scale),
        crop_width: photoSize,
        crop_height: photoSize
    });
}
