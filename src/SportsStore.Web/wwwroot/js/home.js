$(function () {
    var shelf = $("[data-home-shelf]");
    if (shelf.length === 0) {
        return;
    }

    var cards = shelf.find("[data-category]");
    var empty = shelf.find(".home-empty");

    shelf.on("click", "[data-filter]", function () {
        var filter = $(this).attr("data-filter");
        shelf.find("[data-filter]").removeClass("is-selected").attr("aria-pressed", "false");
        $(this).addClass("is-selected").attr("aria-pressed", "true");

        var shown = 0;
        cards.each(function () {
            var match = filter === "all" || $(this).attr("data-category") === filter;
            $(this).toggleClass("d-none", !match);
            if (match) {
                shown += 1;
            }
        });

        empty.toggleClass("d-none", shown > 0);
    });
});
