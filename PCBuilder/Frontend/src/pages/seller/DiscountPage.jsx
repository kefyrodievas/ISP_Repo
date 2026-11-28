import { useParams } from 'react-router-dom'
import { useState } from 'react'
import { computerParts, prices } from '../../data/mockData'

function DiscountPage() {
    const { id } = useParams()
    const component = computerParts.find((component) => component.id.toString() === id)

    const [price, setPrice] = useState(
        prices.findLast((price) => price.partId.toString() === id)?.price ?? 0
    )
    const [startDate, setStartDate] = useState('')
    const [endDate, setEndDate] = useState('')

    function HandleSave() {
        alert('Akcijos išsaugojimas bus galimas prijungus duomenų bazę.')
    }

    if (!component) {
        return (
            <section className="order-details-page">
                <div className="page-heading">
                    <h1>Akcijos taikymas</h1>
                </div>

                <div className="order-details-empty">
                    <h2>Komponentas nerastas</h2>
                    <p>Pasirinktas komponentas neegzistuoja arba nebėra pasiekiamas.</p>

                    <div className="order-cancel-actions">
                        <a href="/configurations" className="secondary-button">
                            Komponentai
                        </a>
                        <a href="/" className="primary-button">
                            Į pagrindinį puslapį
                        </a>
                    </div>
                </div>
            </section>
        )
    }

    return (
        <section className="order-details-page">
            <div className="page-heading">
                <h1>Akcijos taikymas</h1>
            </div>

            <div className="orders-table-container">
                <div className="order-details-empty">
                    <table className="orders-table">
                        <tbody>
                            <tr>
                                <td>Procentai</td>
                                <td>
                                    <div className="payment-field" style={{ width: '50%' }}>
                                        <input
                                            type="number"
                                            value={price}
                                            onChange={(event) => setPrice(event.target.value)}
                                        />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Pradžios data</td>
                                <td>
                                    <div className="payment-field">
                                        <input
                                            type="date"
                                            value={startDate}
                                            style={{ height: '50px', border: '1px solid lightgray', borderRadius: '7px', fontSize: '14px' }}
                                            onChange={(event) => setStartDate(event.target.value)}
                                        />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Pabaigos data</td>
                                <td>
                                    <div className="payment-field">
                                        <input
                                            type="date"
                                            value={endDate}
                                            style={{ height: '50px', border: '1px solid lightgray', borderRadius: '7px', fontSize: '14px' }}
                                            onChange={(event) => setEndDate(event.target.value)}
                                        />
                                    </div>
                                </td>
                            </tr>
                        </tbody>
                    </table>

                    <div style={{ marginTop: '45px', marginBottom: '20px' }}>
                        <button className="primary-button" onClick={HandleSave}>
                            Išsaugoti
                        </button>
                    </div>

                    <div className="order-cancel-actions">
                        <a href={'/components/' + id} className="secondary-button">
                            Komponentas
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

export default DiscountPage