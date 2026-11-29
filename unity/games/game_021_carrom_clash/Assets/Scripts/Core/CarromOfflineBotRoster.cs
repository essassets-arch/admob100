using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public struct OfflineFemaleBotProfile
    {
        public int Index;
        public string DisplayName;
        public string CityClub;
        public int EloRating;
        public string StrikerId;
    }

    /// <summary>
    /// 100-Profile Female Club Fallback Bot Roster mirrored 1:1 with `services/carrom-aws-api/src/modules/carrom/botRoster100.ts`
    /// so Offline "vs AI Bot" matches feel equally authentic, varied, and social.
    /// </summary>
    public static class CarromOfflineBotRoster
    {
        public static readonly string[] Names100 =
        {
            "Ananya_Striker", "Diya_Mumbai", "Riya_Queen", "Priya_Jaipur", "Kavya_Crown",
            "Neha_Flick", "Aisha_Dubai", "Meera_Lotus", "Tara_Club", "Sanya_Ace",
            "Ishita_Pro", "Pooja_Classic", "Shreya_Gold", "Nandini_Bank", "Aditi_Spark",
            "Tanvi_Royal", "Simran_Strike", "Kriti_Cut", "Mansi_Jade", "Divya_Pearl",
            "Roshni_Vibe", "Sneha_Pocket", "Aarohi_Star", "Jhanvi_Silk", "Palak_Swift",
            "Komal_Smooth", "Sakshi_Shot", "Ritika_Glow", "Khushi_Play", "Bhavna_Master",
            "Payal_Charm", "Vidhi_Board", "Nidhi_Edge", "Swati_Aim", "Preeti_Grace",
            "Kajal_Shine", "Radhika_Rim", "Sonal_Glide", "Ritu_Spin", "Meghna_Flash",
            "Trisha_Wave", "Anjali_Pure", "Nikita_Pulse", "Suhani_Bliss", "Shruti_Zen",
            "Garima_Peak", "Prerna_Touch", "Alisha_Nova", "Zoya_Mirage", "Sana_Velvet",
            "Kiara_Dazzle", "Vanya_Crest", "Myra_Aura", "Navya_Frost", "Avni_Bloom",
            "Ira_Horizon", "Inaya_Breeze", "Sara_Orbit", "Noor_Amber", "Fatima_Ruby",
            "Riddhi_Lucky", "Siddhi_Win", "Prachi_Clean", "Juhi_Sweet", "Kiran_Ray",
            "Mahima_Pride", "Rupali_Fine", "Chitra_Art", "Sejal_Surat", "Hetvi_Gujju",
            "Mitali_Hero", "Foram_Joy", "Binal_Crisp", "Kinjal_Swift", "Dhara_Flow",
            "Pankti_Line", "Jinal_Spot", "Hetal_Gold", "Vaishali_Gem", "Manisha_Bold",
            "Elena_Rose", "Sofia_Crown", "Maya_Breeze", "Chloe_Ace", "Zara_Spark",
            "Layla_Moon", "Nadia_Silk", "Hana_Sakura", "Yuki_Maple", "Mina_Jade",
            "Amina_Pearl", "Farah_Star", "Lina_Prism", "Aarya_Elite", "Reva_Strike",
            "Charvi_Club", "Veda_Royal", "Sia_Pocket", "Nisha_Night", "Tanya_Queen"
        };

        private static readonly string[] Cities =
        {
            "Mumbai Club", "Jaipur Haveli", "Delhi Pavilion", "Ahmedabad Heritage", "Pune Lounge",
            "Bengaluru Royal", "Hyderabad Nizams", "Surat Silk", "Kolkata Classic", "Dubai Majlis"
        };

        private static readonly string[] Strikers =
        {
            "striker_cobalt_comet", "striker_crimson_lotus", "striker_kyoto_jade",
            "striker_brass_dynasty", "striker_obsidian_gold", "striker_royal_sapphire"
        };

        public static OfflineFemaleBotProfile PickRandomNearElo(int playerElo, int avoidIndex = -1)
        {
            int idx = Random.Range(0, Names100.Length);
            if (idx == avoidIndex) idx = (idx + 17) % Names100.Length;
            int elo = Mathf.Clamp(playerElo + Random.Range(-95, 110), 1020, 1720);
            return new OfflineFemaleBotProfile
            {
                Index = idx,
                DisplayName = Names100[idx],
                CityClub = Cities[idx % Cities.Length],
                EloRating = elo,
                StrikerId = Strikers[idx % Strikers.Length]
            };
        }
    }
}
