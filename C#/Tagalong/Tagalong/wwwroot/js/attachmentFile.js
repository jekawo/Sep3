// Creates a temporary browser URL for an authenticated attachment.
window.attachmentFiles = {
    open: function (fileName, contentType, content) {
        const blob = new Blob([content], {
            type: contentType
        });

        const url = URL.createObjectURL(blob);

        const link = document.createElement("a");

        link.href = url;
        link.download = fileName;

        document.body.appendChild(link);
        link.click();
        link.remove();

        // Release the temporary browser URL.
        setTimeout(() => URL.revokeObjectURL(url), 60000);
    }
};