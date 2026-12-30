const field = $("[name=Image]");
const container = $("#imageResult");

export function showFinalPhoto(photo) {
    field.val(photo.split(",")[1]).valid();
    container.find("img").attr("src", photo);
    container.prop("hidden", false);
}

export function clearFinalPhoto() {
    field.val("");
    container.find("img").removeAttr("src");
    container.prop("hidden", true);
}
