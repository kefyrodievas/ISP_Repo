import { useState, useEffect } from 'react';
import ConfigurationCart from '../Orders/ConfigurationCart'

const URL = "/api/configurations";

function ConfigurationListPage() {
    const [builds, setBuilds] = useState([]);
    const [loading, setLoading] = useState(true)
    const [deleteId, setDeleteId] = useState(null);

    useEffect(() => {
        async function loadBuilds() {
            setLoading(true);

            const response = await fetch(URL)
            if (response.ok) {
                setBuilds(await response.json());
            }
            else if (response.status === 401) {
                alert("Norėdami peržiūrėti komplektacijas, prisijunkite kaip pirkėjas")
            }
            else {
                alert("Įvyko klaida")
            }

            setLoading(false);
        }
        loadBuilds();

    }, []);

    useEffect(() => {}, [deleteId])
    
    
    async function HandleDelete() {
        const response = await fetch(`${URL}/${deleteId}`, {
                method: "DELETE"
            })
        if (response.ok) window.location.reload();
        else alert(response.body);

        setDeleteId(null);
    }
    
    return (
        <section className="orders-page">
            <div className="page-heading">
                <h1>Komplektacijos</h1>
            </div>
            
            <a className="primary-button"
               style={{margin: "15px"}}
               href="/configurations/new/build"
            >Kurti naują komplektaciją
            </a>

            <div className="orders-table-container">

                <table className="orders-table">
                    <thead>
                    <tr>
                        <th>Komplektacija</th>
                        <th>Pavadinimas</th>
                        <th>Kompiuterio dalys</th>
                        <th></th>
                        <th></th>
                    </tr>
                    </thead>

                    <tbody>
                    {loading ? null : (builds.map((build) => (
                        <tr key={build.id}>
                            <td>{build.id}</td>
                            <td>{build.name}</td>
                            <td>
                                <span className="order-components">
                                    {build.parts.map(part => part.name).slice(0, 3).join(', ') + '...'}
                                </span>
                            </td>
                            <td><ConfigurationCart build={build.id} /></td>
                            <td>
                                <a
                                    href={`/configurations/${build.id}/build`}
                                    className="order-details-link"
                                >
                                    Peržiūrėti/Redaguoti
                                </a>
                            </td>
                            <td>
                                <button className="danger-button" onClick={() => setDeleteId(build.id)}>Ištrinti</button>
                            </td>
                        </tr>
                    )))}
                    </tbody>
                </table>
            </div>

            <a href="/" className="secondary-button">
                Į pagrindinį puslapį
            </a>

            {deleteId != null && (
                <div className="modal-overlay">
                    <div className="modal" role="dialog" aria-modal="true" aria-labelledby="logout-title">
                        <h2 id="logout-title">Ar tikrai norite ištrinti komplektaciją? (id: {deleteId})</h2>
                        <div className="modal-actions">
                            <button type="button" className="secondary-button" onClick={() => setDeleteId(null)}>
                                Atšaukti
                            </button>
                            <button type="button" className="danger-button" onClick={() => HandleDelete()}>
                                Ištrinti
                            </button>
                        </div>
                    </div>
                </div>)}
        </section>
        
        
    )
}

export default ConfigurationListPage
