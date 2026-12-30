import { PhotoError } from "./photo-error.js";

const allowedTypes = ["image/png", "image/jpeg"];
const signatures = ["iVBORw0KGgo", "/9j/"];

export async function readImageFile(file) {
    if (!allowedTypes.includes(file.type))
        throw invalidImage();

    const photo = await readAsDataUrl(file);
    const content = photo.split(",")[1];

    if (!signatures.some(signature => content.startsWith(signature)))
        throw invalidImage();

    try {
        await loadImage(photo);
    }
    catch {
        throw invalidImage();
    }

    return photo;
}

export async function loadImage(photo) {
    const image = new Image();
    image.src = photo;
    await image.decode();

    return image;
}

function readAsDataUrl(file) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.onerror = () => reject(invalidImage());
        reader.readAsDataURL(file);
    });
}

function invalidImage() {
    return new PhotoError("The file is not a valid PNG or JPEG image.");
}
