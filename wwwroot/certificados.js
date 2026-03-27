let idperson = null;

// 🔍 Buscar persona
async function buscar() {
    const dni = document.getElementById("dni").value;

    const res = await fetch(`/api/personal/dni/${dni}`);
    const data = await res.json();

    idperson = data.Idperson;

    document.getElementById("persona").innerHTML =
        data.Apellidos + " " + data.Nombres;
}

// 📤 Subir certificado
document.getElementById("form").addEventListener("submit", async e => {
    e.preventDefault();

    const formData = new FormData(e.target);
    formData.append("Idperson", idperson);

    const res = await fetch("/api/certificados/upload", {
        method: "POST",
        body: formData
    });

    const data = await res.json();

    alert("Subido!");
});