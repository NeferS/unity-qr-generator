// Remembers the app color for the loading screen (WebGLTemplates/QrGenerator)
mergeInto(LibraryManager.library, {
    SaveThemeColor: function (colorPtr) {
        try {
            localStorage.setItem("qr-generator-color", UTF8ToString(colorPtr));
        } catch (e) {
            // Storage is blocked, the loading screen keeps its default color
        }
    }
});
