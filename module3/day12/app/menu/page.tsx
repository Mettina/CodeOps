import Link from 'next/link';

const dishData = [
  { slug: 'margherita', name: 'Margherita Pizza' },
  { slug: 'carbonara', name: 'Spaghetti Carbonara' },
  { slug: 'caesar', name: 'Caesar Salad' },
];

async function getDishes() {
  return dishData;
}

export default async function MenuPage() {
  const dishes = await getDishes();

  return (
    <>
      <h2>Menu</h2>
      <ul className="menu-list">
        {dishes.map((d) => (
          <li key={d.slug}>
            <Link href={`/menu/${d.slug}`}>{d.name}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}