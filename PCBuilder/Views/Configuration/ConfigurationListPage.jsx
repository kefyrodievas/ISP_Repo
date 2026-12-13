import { useState } from 'react';
import { useApi } from '../../Services/Api/Shared/apiClient'
import ConfigurationCart from '../Orders/ConfigurationCart'

const URL = "/api/configurations";

function ConfigurationListPage() {
    const { data: builds, error, loading } = useApi(URL)
    const [deleteId, setDeleteId] = useState(null);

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

            <div className="orders-table-container cfg-table">

                <table className="orders-table">
                    <thead>
                    <tr>
                        <th>Komplektacija</th>
                        <th>Pavadinimas</th>
                        <th>Kompiuterio dalys</th>
                        <th>Kiekis</th>
                        <th></th>
                        <th></th>
                    </tr>
                    </thead>

                    <tbody>
                    {loading || error || !builds?.length ? (
                        <tr><td colSpan={6}>
                            {loading ? 'Kraunama…' : error?.status === 401 || error?.status === 403
                                ? 'Norėdami matyti komplektacijas, prisijunkite kaip pirkėjas.'
                                : error?.message || 'Išsaugotų komplektacijų nėra.'}
                        </td></tr>
                    ) : (builds.map((build) => (
                        <tr key={build.id}>
                            <td>{build.id}</td>
                            <td>{build.name}</td>
                            <td>
                                <span className="order-components">
                                    {build.parts?.length ? build.parts.slice(0, 3).map(part => part.name).join(', ') + (build.parts.length > 3 ? '…' : '') : 'Dalių nėra'}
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
