(() => {
    const form = document.querySelector(".hotspots-filters");
    if (!form) return;

    const carga = document.getElementById("hotspots-loading");
    const provincia = form.elements.namedItem("Provincia");
    const canton = form.elements.namedItem("Canton");
    const distrito = form.elements.namedItem("Distrito");
    const ruta = form.elements.namedItem("Ruta");
    const url = form.dataset.geographyUrl;
    let request = null;
    let sequence = 0;
    let catalogoGeograficoCargado = false;

    const reemplazar = (select, placeholder, opciones, conservar = true) => {
        const valor = conservar ? select.value || select.dataset.current : "";
        select.replaceChildren(new Option(placeholder, ""));
        for (const opcion of opciones ?? []) select.add(new Option(opcion, opcion));
        select.value = opciones?.includes(valor) ? valor : "";
    };

    const cargar = async (origen) => {
        request?.abort();
        const actual = ++sequence;
        request = new AbortController();
        const parametros = new URLSearchParams();
        if (origen === "ruta") {
            if (ruta.value) parametros.set("ruta", ruta.value);
        } else {
            if (provincia.value) parametros.set("provincia", provincia.value);
            if (canton.value) parametros.set("canton", canton.value);
            if (distrito.value) parametros.set("distrito", distrito.value);
        }

        for (const combo of [provincia, canton, distrito, ruta]) combo.disabled = true;
        try {
            const respuesta = await fetch(`${url}?${parametros}`, {
                signal: request.signal,
                headers: { Accept: "application/json" }
            });
            if (!respuesta.ok) throw new Error("No fue posible cargar las ubicaciones.");
            const datos = await respuesta.json();
            if (actual !== sequence) return;

            if (origen === "ruta") {
                // No reemplazar el catálogo completo de provincias al consultar una ruta.
                // Si la ruta pertenece a una sola provincia, la seleccionamos automáticamente.
                if (provincia.options.length <= 1)
                    reemplazar(provincia, "Todas", datos.provincias, false);
                if (datos.provincias?.length === 1 && provincia.options.namedItem(datos.provincias[0]))
                    provincia.value = datos.provincias[0];
                reemplazar(canton, "Todos", datos.cantones);
                reemplazar(distrito, "Todos", datos.distritos);
            } else {
                if (!catalogoGeograficoCargado)
                    reemplazar(provincia, "Todas", datos.provincias);
                reemplazar(ruta, "Todas", datos.rutas);
                if (provincia.value) reemplazar(canton, "Todos", datos.cantones);
                else reemplazar(canton, "Todos", [], false);
                if (canton.value) reemplazar(distrito, "Todos", datos.distritos);
                else reemplazar(distrito, "Todos", [], false);
            }

            provincia.disabled = false;
            canton.disabled = !provincia.value;
            distrito.disabled = !canton.value;
            ruta.disabled = false;
            catalogoGeograficoCargado = true;
        } catch (error) {
            if (error.name !== "AbortError" && actual === sequence)
                form.dataset.geographyError = error.message;
        }
    };

    provincia.addEventListener("change", () => {
        canton.value = "";
        distrito.value = "";
        cargar("ubicacion");
    });

    canton.addEventListener("change", () => {
        distrito.value = "";
        cargar("ubicacion");
    });

    distrito.addEventListener("change", () => cargar("ubicacion"));

    ruta.addEventListener("change", () => {
        if (!ruta.value) {
            cargar("ubicacion");
            return;
        }
        cargar("ruta");
    });

    form.addEventListener("submit", () => {
        form.setAttribute("aria-busy", "true");
        if (carga) carga.hidden = false;
        document.body.classList.add("dashboard-is-loading");
    });

    for (const combo of [provincia, canton, distrito, ruta]) {
        const valor = combo.dataset.current;
        if (valor) combo.add(new Option(valor, valor));
        combo.value = valor || "";
    }
    cargar(ruta.dataset.current ? "ruta" : "ubicacion");
})();
