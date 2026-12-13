import { useState, useEffect } from 'react';
import { useApi } from '../../Services/Api/Shared/apiClient'
import ConfigurationCart from '../Orders/ConfigurationCart'

const URL = "/api/configurations";

function ConfigurationListPage() {
    const { data: builds, errorcomponent, loadingcomponent } = useApi(`/api/configurations`)
    const [loading, setLoading] = useState(true)
    const [deleteId, setDeleteId] = useState(null);
    const [errorMessage, setErrorMessage] = useState("");

    // useEffect(() => {
    //     async function loadBuilds() {
    //         setLoading(true);

    //         const response = await fetch(URL)
    //         if (response.ok) {
    //             setBuilds(await response.json());
    //         }
    //         else {
    //             setErrorMessage
    //         }

    //         setLoading(false);
    //     }
    //     loadBuilds();

    // }, []);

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
                    {builds == null ? (
                        errorcomponent == null ?
                            (<h4>Išsaugotų komplektacijų nėra</h4>) :
                            (<h4>{errorcomponent}</h4>)
              ) : (builds.map((build) => (
                        <tr key={build.id}>
                            <td>{build.id}</td>
                            <td>{build.name}</td>
                            <td>
                                <span className="order-components">
                                    {build.parts.map(part => part.name).slice(0, 3).join(', ') + '...'}
                                </span>
                            </td>
                            <td><ConfigurationCart build={build} /></td>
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
