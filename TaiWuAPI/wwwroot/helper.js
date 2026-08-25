window.taiwuHelper = {
    copyText: async function (text) {
        await navigator.clipboard.writeText(text);
    },
    copyElementText: async function (id) {
        const element = document.getElementById(id);
        if (element) {
            const disclosures = Array.from(element.querySelectorAll("details"));
            const openStates = disclosures.map(disclosure => disclosure.open);
            disclosures.forEach(disclosure => disclosure.open = true);
            const text = element.innerText;
            disclosures.forEach((disclosure, index) =>
                disclosure.open = openStates[index]);
            await navigator.clipboard.writeText(text);
        }
    },
    printRecommendation: function () {
        window.print();
    },
    printPage: function () {
        window.print();
    },
    focusElement: function (id) {
        const element = document.getElementById(id);
        if (element) {
            element.focus();
        }
    }
};
