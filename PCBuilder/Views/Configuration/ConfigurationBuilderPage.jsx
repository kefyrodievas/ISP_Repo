import { useParams, useNavigate } from 'react-router-dom'
import { useEffect, useState } from 'react'

const URL = "/api/configurations";

function ConfigurationBuilderPage() {
    const { id } = useParams()
    const [build, setBuild] = useState(null);
    const [name, setName] = useState("");
    const [description, setDescription] = useState("");
    const [price, setPrice] = useState(0);
    const [errorMessage, setErrorMessage] = useState(null);
    let navigate = useNavigate();

    useEffect(() => {
        async function getBuild() {
            if (id != "new") {
                const response = await fetch(`${URL}/${id}`);
                if (response.ok) {
                    const b = await response.json();
                    setBuild(b);
                    setName(b.name);
                    setDescription(b.description);
                    setPrice(b.price);
                }
                else setErrorMessage(await response.text());
            }
            else {
                const response = await fetch('/api/auth/me');
                if (!response.ok) setErrorMessage("Norėdami kurti naują komplektaciją, prisijunkite kaip vartotojas");
            }
        }
        getBuild();
    }, []);
    if (id == "new" && errorMessage != null) {
        return (
            <section className="order-details-page">
                <div className="page-heading">
                    <h1>Komplektacijos peržiūra</h1>
                </div>

                <div className="order-details-empty">
                    <p>{errorMessage}</p>
                    
                    <div className="order-cancel-actions">
                        <a href="/configurations" className="secondary-button">
                            Komplektacijos
                        </a>
                        <a href="/" className="primary-button">
                            Į pagrindinį puslapį
                        </a>
                    </div>
                </div>
            </section>
        )
    }
    else if (!build && id != "new") {
        return (
            <section className="order-details-page">
                <div className="page-heading">
                    <h1>Komplektacijos peržiūra</h1>
                </div>

                <div className="order-details-empty">
                    { errorMessage == null ? (
                        <div>
                            <h2>Komplektacija nerasta</h2>
                            <p>Pasirinkta komplektacija neegzistuoja arba nebėra pasiekiama.</p>
                        </div>
                    ) : (<p>{errorMessage}</p>)
                    }
                    
                    <div className="order-cancel-actions">
                        <a href="/configurations" className="secondary-button">
                            Komplektacijos
                        </a>
                        <a href="/" className="primary-button">
                            Į pagrindinį puslapį
                        </a>
                    </div>
                </div>
            </section>
        )
    }
    else {
        let total = 0
        if (id !== "new") {
            build.parts.map(part => total += +(part.price * part.quantity * (1 - part.discount * 0.01)).toFixed(2))
        }
        
        async function HandleSave() {
            const message = document.getElementById("SaveErrorMessage");
            if (id == "new") {
                const request = await fetch(URL, {
                    method: "POST",
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({name, description, price})
                });

                if (request.ok) {
                    message.textContent = "Išsaugota";
                    message.style.color = "green";
                    const b = await request.json();
                    navigate(`/configurations`);
                }
                else {
                    message.textContent = "Nepavyko išsaugoti";
                    message.style.color = "red";
                }
            }
            else {
                const request = await fetch(`${URL}/${id}`, {
                    method: "PUT",
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({name, description, price})
                });

                if (request.ok) {
                    message.textContent = "Išsaugota";
                    message.style.color = "green";
                }
                else {
                    message.textContent = "Nepavyko išsaugoti";
                    message.style.color = "red";
                }
            }
        }

        let tr_flag;
        tr_flag = 0;
        
        function HandleRowClick(pid){
            if (tr_flag === 0){
                location.replace(`/catalog/${pid}`)
            }
        }

        async function HandleDelete(pid){
            tr_flag = 1;
            setTimeout(reset, 1000);
            const message = document.getElementById("SaveErrorMessage");
            
            const response = await fetch(`${URL}/${id}/part/${pid}`, {
                method: "DELETE"
            })
            if (!response.ok) message.textContent = await response.text();
            else window.location.reload();
        }
        
        function reset(){
            tr_flag=0;
        }
        
        function changeTitle(e) {
            var text = document.getElementById("changes-text");
            text.textContent = "Yra neišsaugotų pakeitimų";
            setName(e.target.value)
        }
        
        function changeDescription(e) {
            var text = document.getElementById("changes-text");
            text.textContent = "Yra neišsaugotų pakeitimų";
            setDescription(e.target.value)
        }
        
        function changePriceLimit(e) {
            var text = document.getElementById("changes-text");
            text.textContent = "Yra neišsaugotų pakeitimų";
            setPrice(e.target.value)
        }
        
        async function checkCompatibility() {
            var block = document.getElementById("compatibility-result-block");
            var text = document.getElementById("compatibility-result-text");

            const response = await fetch(`${URL}/${id}/compatibility`);

            if (response.ok) {
                const r = await response.json()
                if (r.length == 0) {
                    text.textContent = "Visos dalys dera tarpusavyje.";
                    text.style.color = "green";
                }
                else {
                    var errors = "Nedera: \n"
                    r.forEach((curr) => {
                        errors = errors + curr[0] + " ir " + curr[1] + ": " + curr[2] + '\n';
                    });
                    text.textContent = errors;
                    text.style.color = "red";
                }
            }
            else {
                text.style.color = "red";
                text.textContent = await response.text();
            }

            block.style.display = "block";
        }

        return (
            <section className="order-details-page">
                <div className="page-heading">
                    <h1>Komplektacijos kūrimas/redagavimas</h1>
                </div>

                <div className="orders-table-container">

                    <div className="order-details-empty">

                        <table className="orders-table">
                            <tbody>
                            <tr>
                                <td>Pavadinimas</td>
                                <td>
                                    <div className="payment-field">
                                        <input
                                            type="text"
                                            value={name}
                                            onChange={(e) => changeTitle(e)}
                                        />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Aprašymas</td>
                                <td>
                                    <div className="payment-field">
                                        <textarea
                                            value={description}
                                            style={{height: "50px", border: "1px solid lightgray", borderRadius: "7px", fontSize: "14px"}}
                                            onChange={(e) => changeDescription(e)}
                                        />
                                    </div>

                                </td>
                            </tr>
                            <tr>
                                <td>Kainos limitas</td>
                                <td>
                                    <div className="payment-field" style={{width: "50%"}}>
                                        <input
                                            type="number"
                                            min = "0"
                                            value={price}
                                            onChange={(e) => changePriceLimit(e)}
                                        />
                                    </div>
                                </td>
                            </tr>
                            </tbody>
                        </table>

                        <h3>Kompiuterio dalys</h3>
                        
                        <table className="orders-table" style={{marginBottom: "0px"}}>
                            <thead>
                                <tr>
                                    <th>Kompiuterio dalies pavadinimas</th>
                                    <th>Kiekis</th>
                                    <th>Kaina</th>
                                    <th>Nuolaida</th>
                                    <th>Kaina po nuolaidos</th>
                                    <th></th>
                                </tr>
                            </thead>
                            <tbody>
                            {
                                id !== "new" ? build.parts.map((part) => (
                                <tr key={part.id} onClick={() => HandleRowClick(part.id)}>
                                    <td>{part.name}</td>
                                    <td>{part.quantity}</td>
                                    <td>{part.price} €</td>
                                    <td style={{fontWeight: "normal", fontSize: "13px", color: "#465267"}}>{part.discount} %</td>
                                    <td>{+(part.price - part.price * part.discount * 0.01).toFixed(2)} €</td>
                                    <td style={{padding: "7px"}}><button className="order-details-link" onClick={() => HandleDelete(part.id)}>Ištrinti</button></td>
                                </tr>
                                )) : null
                            }
                            </tbody>
                        </table>

                        <a className="primary-button"
                                style={{marginBottom: "30px", marginLeft: "20px", marginTop: "10px"}}
                                href="/catalog"
                        >
                            Pridėti
                        </a>

                        <table className="orders-table">
                            <tbody>
                                <tr>
                                    <td>Bendra kaina ir kainos limitas</td>
                                    {
                                        total > price ?
                                        <td style={{color: "red"}}>{total} € / {price} €</td> : 
                                        <td style={{color: "green"}}>{total} € / {price} €</td>
                                    }
                                    
                                </tr>
                            </tbody>
                        </table>

                        <button className="primary-button"
                                style={{backgroundColor: "indigo"}}
                                onClick={checkCompatibility}>
                            Patikrinti suderinamumą
                        </button>

                        <div id="compatibility-result-block" style={{display: "none", marginTop: "15px"}}>
                            <p id="compatibility-result-text" style={{whiteSpace: "pre-line"}}/>
                        </div>

                        <div id="changes_block" style={{marginTop: "25px"}}>
                            <p id="changes-text"/>
                        </div>
                        
                        <div style={{marginTop: "45px", marginBottom: "20px"}}>
                            <button className="primary-button"
                            onClick={HandleSave}>
                                Išsaugoti
                            </button>
                        </div>
                        <p id="SaveErrorMessage" />

                        <div className="order-cancel-actions">
                            <a href="/configurations" className="secondary-button">
                                Komplektacijų sąrašas
                            </a>

                            <a href="/" className="secondary-button">
                                Į pagrindinį puslapį
                            </a>
                        </div>
                    </div>
                </div>
            </section>
        )
    }

    
}

export default ConfigurationBuilderPage