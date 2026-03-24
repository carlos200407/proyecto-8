document.getElementById("formRegistro").addEventListener("submit", async function(e){
e.preventDefault();

let data = {
ruc: document.getElementById("ruc").value,
nombreempr: document.getElementById("empresa").value,
dni: document.getElementById("dni").value,
nombres: document.getElementById("nombres").value,
apellidos: document.getElementById("apellidos").value,
fechaHrReg: new Date().toISOString(),
numreloj: document.getElementById("reloj").value,
estado: 1,
obser: "Registro web",
fechin: new Date().toISOString()
};

try{

let response = await fetch("http://localhost:5000/api/registro",{
method:"POST",
headers:{
"Content-Type":"application/json"
},
body: JSON.stringify(data)
});

let result = await response.json();

document.getElementById("respuesta").innerText =
"Respuesta API: " + JSON.stringify(result);

}catch(error){

document.getElementById("respuesta").innerText =
"Error conectando con la API";

}

});
