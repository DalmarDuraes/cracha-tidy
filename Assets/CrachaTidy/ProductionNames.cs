using System;
using System.Collections.Generic;

namespace CrachaTidy
{
    internal static class ProductionNames
    {
        // Each list consists of single tokens, so splitting a generated name is unambiguous.
        // Given names and family names are shared across the international office.
        private static readonly string[] Given = (
            "Avery Jordan Taylor Maya Morgan Elijah Mason Zoe Harper Riley Cameron Logan Madison Isaiah Caleb Ethan Noah Liam Aiden Chloe Emma Olivia Natalie Savannah " +
            "Camille Émile Maëlle Olivier Elliot Sophie Léa Félix Étienne Mathilde Lucien Pascale Rémi Léonie Sabine Antoine Clément Delphine Hélène Jules Élodie Marius Élise Nadine " +
            "Alice Arthur Beatrice Florence Henry Imogen Oliver Poppy Alistair Eleanor Harvey Lucy Oscar Ruby Stanley Matilda Edmund Harriet Wilfred Clara Miles Felix Angus Edith " +
            "Alejandra Camila Diego Emiliano Lucía Mateo Renata Valeria Gael Ximena Marisol Joaquín Esteban Mariela Ignacio Ramiro Paloma Valentina Alma Adrián Fernanda Daniela Iker Noelia " +
            "Amélia Beatriz Florencia Júlia Mateus Rafael Vitória Caio Bento Luísa Joana Inês Bruno André Helena Marisa Thiago Davi Lara Cecília Teresa Leandro Gabriela Isadora " +
            "Amélie Anika Chiara Ingrid Jakub Luca Marta Nikos Anja Astrid Henrik Sigrid Freja Anselm Leon Greta Marek Zofia Lena Klara Michal Eszter András Ioana").Split(' ');

        private static readonly string[] Middle = (
            "Rose James Marie Louise Anne Jean Grace Jane Leigh Lee Quinn Blake Hope Faith Jade Claire Paige Elise June Wren " +
            "Paul Irène Yves Luc Anne-Marie François Pierre Charles Louis Marc Claude Sylvie Aline Agnes Ruth Pearl Faye May Eve Hugh " +
            "José María Isabel Elena Antonio Ana Carmen Pilar Rocío Luz Sol Nieves Blanca Ángel Raúl Rosa Amparo Paz Eloísa Reyes " +
            "João Luís Manuel Miguel Carlos Manuelito Sofia Rita Luzia Bruna Lúcia Alice Nina Vera Marta Inácio Leonor Aurora Raquel Noemi " +
            "Katarina Jan Nils Eva Anna Maria Emil Karl Viktor Nora").Split(' ');

        private static readonly string[] Family = (
            "Brooks Bennett Carter Hayes Reed Sullivan Washington Parker Coleman Mitchell Green Ford Young Brown King Howard Lewis Baker Watson Hill James Foster " +
            "Bouchard Côté Dubois Gagnon Lavoie Roy Tremblay Campbell Ouellet Leclerc Poirier Gauthier Bélanger Hébert Lapointe Desjardins Morin Cormier O’Brien Reid Sinclair Fraser " +
            "Atkinson Clarke Fletcher Hughes Mills Shaw Turner Whitaker Abbott Barker Chapman Cooper Dawson Edwards Grant Hall Jennings Lloyd Spencer Walker Wood Wright " +
            "Aguilar Cabrera García Méndez Morales Reyes Santiago Vargas Acosta Delgado Escobar Flores Guzmán Herrera Ibarra Jiménez León Mendoza Navarro Ortega Paredes Rivas " +
            "Almeida Brito Cardoso Fonseca Oliveira Pereira Rojas Silva Azevedo Barros Campos Cruz Duarte Esteves Faria Gomes Lima Machado Matos Ramos Santos Teixeira " +
            "Bernard Bianchi Costa Hansen Kowalski Martin Novák Schneider Andersen Bauer Dubček Fischer Gruber Horváth Ivanov Jensen Kozłowski Lindberg Meyer Neri Rossi Weber").Split(' ');

        public static int Capacity => Given.Length * Middle.Length * Family.Length;

        public static string Display(int index)
        {
            int given = index % Given.Length;
            int middle = index / Given.Length % Middle.Length;
            int family = index / (Given.Length * Middle.Length);
            return $"{Given[given]} {Middle[middle]} {Family[family]}";
        }

        public static int IndexOf(string name)
        {
            string[] parts = BadgeRoster.NameKey(name).Split(' ');
            if (parts.Length != 3)
                return -1;
            int given = Find(Given, parts[0]);
            int middle = Find(Middle, parts[1]);
            int family = Find(Family, parts[2]);
            return given < 0 || middle < 0 || family < 0 ? -1 : given + Given.Length * (middle + Middle.Length * family);
        }

        public static void Validate()
        {
            Check(Given);
            Check(Middle);
            Check(Family);

            static void Check(string[] pool)
            {
                var unique = new HashSet<string>(StringComparer.Ordinal);
                foreach (string item in pool)
                    if (!unique.Add(BadgeRoster.NameKey(item)))
                        throw new InvalidOperationException($"Duplicate name token: {item}");
            }
        }

        private static int Find(string[] pool, string key) =>
            Array.FindIndex(pool, item => BadgeRoster.NameKey(item) == key);
    }
}
