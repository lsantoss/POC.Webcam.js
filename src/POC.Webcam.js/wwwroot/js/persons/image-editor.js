import { loadImage } from "./image-file.js";

export function rotateRight(photo) {
    return rotate(photo, 90);
}

export function rotateLeft(photo) {
    return rotate(photo, -90);
}

export function increaseBrightness(photo) {
    return applyFilter(photo, "brightness(105%)");
}

export function decreaseBrightness(photo) {
    return applyFilter(photo, "brightness(95%)");
}

export function convertToGrayscale(photo) {
    return applyFilter(photo, "grayscale(100%)");
}

async function rotate(photo, degrees) {
    const image = await loadImage(photo);
    const context = createContext(image.naturalHeight, image.naturalWidth);

    context.translate(image.naturalHeight / 2, image.naturalWidth / 2);
    context.rotate(degrees * Math.PI / 180);
    context.drawImage(image, -image.naturalWidth / 2, -image.naturalHeight / 2);

    return exportPhoto(context.canvas, photo);
}

async function applyFilter(photo, filter) {
    const image = await loadImage(photo);
    const context = createContext(image.naturalWidth, image.naturalHeight);

    context.filter = filter;
    context.drawImage(image, 0, 0);

    return exportPhoto(context.canvas, photo);
}

function exportPhoto(canvas, originalPhoto) {
    const isJpeg = originalPhoto.startsWith("data:image/jpeg");

    return canvas.toDataURL(isJpeg ? "image/jpeg" : "image/png");
}

function createContext(width, height) {
    const canvas = document.createElement("canvas");
    canvas.width = width;
    canvas.height = height;

    return canvas.getContext("2d");
}
