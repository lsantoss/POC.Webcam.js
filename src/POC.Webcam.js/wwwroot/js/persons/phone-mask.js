const areaCodeLength = 2;
const suffixLength = 4;
const typingEvents = ["insertText", "insertCompositionText"];

$("#Phone").on("input", event => applyMask(event.currentTarget, event.originalEvent.inputType));

function applyMask(field, inputType) {
    const digits = getDigits(field.value.replace(/^\s*\+55/, ""));
    const prefixLength = digits[areaCodeLength] === "9" ? 5 : 4;
    const maxLength = areaCodeLength + prefixLength + suffixLength;

    if (digits.length > maxLength && !typingEvents.includes(inputType))
        return;

    const isCaretAtEnd = field.selectionStart === field.value.length;
    const digitsBeforeCaret = getDigits(field.value.slice(0, field.selectionStart)).length;

    field.value = format(digits.slice(0, maxLength), prefixLength);

    if (isCaretAtEnd)
        return;

    const position = findPosition(field.value, digitsBeforeCaret, inputType === "deleteContentForward");
    field.setSelectionRange(position, position);
}

function getDigits(text) {
    return text.replace(/[^0-9]/g, "");
}

function format(digits, prefixLength) {
    const areaCode = digits.slice(0, areaCodeLength);
    const prefix = digits.slice(areaCodeLength, areaCodeLength + prefixLength);
    const suffix = digits.slice(areaCodeLength + prefixLength);

    if (areaCode === "")
        return "";

    if (prefix === "")
        return `(${areaCode}`;

    return suffix === "" ? `(${areaCode}) ${prefix}` : `(${areaCode}) ${prefix}-${suffix}`;
}

function findPosition(text, digitCount, skipSeparators) {
    let position = 0;

    for (let count = 0; count < digitCount && position < text.length; position++) {
        if (/[0-9]/.test(text[position]))
            count++;
    }

    while (skipSeparators && position < text.length && /[^0-9]/.test(text[position]))
        position++;

    return position;
}
