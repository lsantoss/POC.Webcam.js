const durationInMilliseconds = 3000;

export function notifySuccess(message) {
    notify(message, { icon: "success", colorClass: "text-bg-success", role: "status" });
}

export function notifyInfo(message) {
    notify(message, { icon: "info", colorClass: "text-bg-info", role: "status" });
}

export function notifyError(messages) {
    return notify(messages, { icon: "error", colorClass: "text-bg-danger", role: "alert" });
}

function notify(messages, { icon, colorClass, role }) {
    const template = document.getElementById("toast-template");
    const toast = $(template.content.firstElementChild.cloneNode(true));

    toast.addClass(colorClass).attr("role", role);
    toast.find("use").attr("href", `/images/toast-icons.svg#${icon}`);

    const line = toast.find(".toast-message").detach();
    toast.find(".toast-body").append([messages].flat().map(message => line.clone().find("span").text(message).end()));

    toast[0].style.setProperty("--toast-duration", `${durationInMilliseconds}ms`);

    toast.find(".btn-close").toggleClass("btn-close-white", colorClass !== "text-bg-info");

    toast.appendTo("#toast-container");

    const instance = new bootstrap.Toast(toast[0], { delay: durationInMilliseconds });

    toast.on("click", () => instance.hide());
    toast.on("hidden.bs.toast", () => toast.remove());

    instance.show();

    return instance;
}
