// Desplaza el contenedor de mensajes hasta el final.
window.chatScrollToBottom = (elementId) => {
    const el = document.getElementById(elementId);
    if (el) {
        el.scrollTop = el.scrollHeight;
    }
};
