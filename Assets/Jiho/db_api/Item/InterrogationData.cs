using System;
using System.Collections.Generic;

// 1. 개별 아이템 데이터 구조
[System.Serializable]
public class ItemData
{
    public string item_id;
    public string item_name;
    public string desc_after;
    public bool is_used_in_int;
}

// 2. 인벤토리 응답 패키지 구조 (success, total_items, inventory 배열)
[System.Serializable]
public class InventoryResponse
{
    public bool success;
    public int total_items;
    public List<ItemData> inventory;
}

// 3. 개별 용의자 데이터 구조
[System.Serializable]
public class SuspectData
{
    public string suspect_id;
    public string name;
    public string profile;
    public string relations; // 이제 JSON이 아니라 일반 string 텍스트!
    public bool arrest_status;
}

// 4. 용의자 응답 패키지 구조
[System.Serializable]
public class SuspectResponse
{
    public bool success;
    public int total_suspects;
    public List<SuspectData> suspects;
}