window.spaceQuiz = {
    async share(text) {
        if (typeof navigator.share === "function") {
            try {
                await navigator.share({ text });
                return "shared";
            } catch (error) {
                if (error.name === "AbortError") return "cancelled";
                throw error;
            }
        }

        if (!navigator.clipboard || typeof navigator.clipboard.writeText !== "function") {
            throw new Error("Clipboard is not available");
        }

        await navigator.clipboard.writeText(text);
        return "copied";
    }
};
