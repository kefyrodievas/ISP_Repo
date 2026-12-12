import ConfigurationCart from '../Orders/ConfigurationCart'

const builds = [
    {
        id: '1',
        title: 'Žaidimų kompiuteris',
        parts: [
            {
                id: 1,
                name: 'AMD Ryzen 7 9700X',
                quantity: 1,
                price: 278.60,
                discount: 0
            },
            {
                id: 2,
                name: 'NVIDIA GeForce RTX 4090',
                quantity: 1,
                price: 2235.70,
                discount: 5
            },
            {
                id: 3,
                name: '8GB DDR4 atminties modulis',
                quantity: 4,
                price: 50.35,
                discount: 0
            }
        ]
    },
]

function ConfigurationListPage() {

    function HandleDelete() {
        if (confirm("Ar tikrai norite ištrinti komplektaciją?")) {
            alert('Šis veiksmas šiuo metu nepasiekiamas.')
        }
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
                    {builds.map((build) => (
                        <tr key={build.id}>
                            <td>{build.id}</td>
                            <td>{build.title}</td>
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
                                <button className="danger-button" onClick={() => HandleDelete()}>Ištrinti</button>
                            </td>
                        </tr>
                    ))}
                    </tbody>
                </table>
            </div>

            <a href="/" className="secondary-button">
                Į pagrindinį puslapį
            </a>
        </section>

    )
}

export default ConfigurationListPage
