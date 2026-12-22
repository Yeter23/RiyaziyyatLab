// Mətni təhlükəsiz (textContent ilə) yazır, sonra $...$ və $$...$$ hissələrini riyazi formaya çevirir
window.mathRender = (el, text) => {
    if (!el) return;
    el.textContent = text ?? "";
    if (window.renderMathInElement) {
        window.renderMathInElement(el, {
            delimiters: [
                { left: "$$", right: "$$", display: true },
                { left: "$", right: "$", display: false }
            ],
            throwOnError: false
        });
    }
};

// Kursorun olduğu yerə işarə yazır. Artıq $...$ daxilindəsə, əlavə $ qoymur
window.mathInsert = (el, snippet) => {
    const start = el.selectionStart ?? el.value.length;
    const end = el.selectionEnd ?? start;
    const before = el.value.slice(0, start);
    const inside = ((before.match(/(?<!\\)\$/g) || []).length % 2) === 1;
    const text = inside ? snippet.replace(/^\$/, "").replace(/\$$/, "") : snippet;

    el.value = before + text + el.value.slice(end);
    const pos = start + text.length;
    el.focus();
    el.setSelectionRange(pos, pos);
    return el.value;
};lkjhgvcx