import { notifyError, notifyInfo, notifySuccess } from "./notifications.js";

const notifiers = {
    "toast-success": notifySuccess,
    "toast-info": notifyInfo,
    "toast-error": notifyError
};

for (const [id, notify] of Object.entries(notifiers)) {
    const message = document.getElementById(id).value;

    if (message !== "")
        notify(message);
}
