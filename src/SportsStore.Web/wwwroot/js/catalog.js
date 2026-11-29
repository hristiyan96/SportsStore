$(function () {
    var form = $("[data-catalog-form]");
    if (form.length === 0) {
        return;
    }

    var results = $("#catalog-results");
    var timer = null;

    function load(url, push) {
        results.attr("aria-busy", "true");
        $.get(url)
            .done(function (html) {
                results.html(html);
                if (push) {
                    history.pushState(null, "", url);
                }
            })
            .always(function () {
                results.attr("aria-busy", "false");
            });
    }

    function queryUrl() {
        return form.attr("action") + "?" + form.serialize();
    }

    form.on("submit", function (event) {
        event.preventDefault();
        clearTimeout(timer);
        load(queryUrl(), true);
    });

    form.on("input", "#search", function () {
        clearTimeout(timer);
        timer = setTimeout(function () {
            load(queryUrl(), true);
        }, 300);
    });

    form.on("change", "#categoryId", function () {
        clearTimeout(timer);
        load(queryUrl(), true);
    });

    results.on("click", "a[data-catalog-page]", function (event) {
        event.preventDefault();
        load(this.href, true);
    });

    window.addEventListener("popstate", function () {
        var current = new URL(window.location.href);
        $("#search").val(current.searchParams.get("search") || "");
        $("#categoryId").val(current.searchParams.get("categoryId") || "");
        load(window.location.href, false);
    });
});
