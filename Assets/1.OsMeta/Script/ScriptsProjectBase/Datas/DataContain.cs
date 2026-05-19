using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

public class DataContain : MonoBehaviour
{
    public GiftDatabase giftDatabase;
   

    public List<DataLevel> listGridLevelData;
    public DataLevel GetDataLevel(int level)
    {
        return listGridLevelData.FirstOrDefault(x => x.level == level);
    }

}
[Serializable]
public class DataLevel
{
    public int level;
    public GridLevelData gridLevelData;
}
