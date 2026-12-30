import { notifyError } from "./notifications.js";

let currentToast = null;

$.validator.setDefaults({ normalizer: value => typeof value === "string" ? value.trim() : value });

$("form").on("invalid-form", (event, validator) => showMessages(validator.errorList.map(error => error.message)));

showMessages($(".field-validation-error, .validation-summary-errors li").get().map(element => element.textContent));

function showMessages(messages) {
    const filledMessages = messages.filter(message => message !== "");

    if (filledMessages.length === 0)
        return;

    currentToast?.hide();
    currentToast = notifyError(filledMessages);
}
