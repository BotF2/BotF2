// CombatUpdate._cs
//
// Copyright (c) 2007 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.


using Supremacy.Diplomacy;
using Supremacy.Entities;
using Supremacy.Game;
using Supremacy.Resources;
using Supremacy.Universe;
using Supremacy.Utility;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Supremacy.Combat
{
    [Serializable]
    public class CombatUpdate
    {

        private List<object> _civList;
        private List<string> _civNameList;
        private List<string> _civShortNameList;
        //private List<string> _civFirePowerList;
        private List<Civilization> _civStatusList;
        //private List<Civilization> FriendlyCivs = new List<Civilization>(); // dummy - just a test if this is helpful to avoid BindingExpression path error:
        //private List<Civilization> OtherCivs = new List<Civilization>();    // dummy - just a test if this is helpful to avoid BindingExpression path error:
        //private int _friendlyEmpireStrength;
        //private int _allHostileEmpireStrength;
        [NonSerialized]
        //private object _sectorString;
        //private string _text;
        private string _CombatUpdate_Text;
        //private string _combatText_CombatUpdate;
        //private int _otherCivStrength = 0;

        //private Dictionary<string, int> civStrengthValues;
        //private string _newline = Environment.NewLine;
        public string _civ_right_1_Name = "";
        public string _civ_right_2_Name = "";
        public string _civ_right_3_Name = "";
        public string _civ_right_4_Name = "";
        public string _civ_right_1_Insignia = "BlackInsignia";
        public string _civ_right_2_Insignia = "BlackInsignia";
        public string _civ_right_3_Insignia = "BlackInsignia";
        public string _civ_right_4_Insignia = "BlackInsignia";
        //private int _civFirePowers1;
        //private int _civFirePowers2;
        //private int _civFirePowers3;
        //private int _civFirePowers4;
        public string _civ_right_1_FirePower_Text = "";
        public string _civ_right_2_FirePower_Text = "";
        public string _civ_right_3_FirePower_Text = "";
        public string _civ_right_4_FirePower_Text = "";
        //private string _civStatus2;// = "";
        //private string _civStatus3;// = "";
        public string _civ_right_1_Status = "";
        public string _civ_right_2_Status = "";
        public string _civ_right_3_Status = "";
        public string _civ_right_4_Status = "";

        //private bool _anyAsset;
        //#pragma warning disable IDE0052 // Remove unread private members
        //private bool Write_Combat_Directly = true;
        //#pragma warning restore IDE0052 // Remove unread private members

        public CombatUpdate(int combatId, int roundNumber, bool standoff, Civilization owner, MapLocation location
            , IList<CombatAssets> friendlyAssets, IList<CombatAssets> hostileAssets)
        {


            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            //CombatHelper.CivName_GetOthers(hostileAssets.ToList());
            //CombatHelper.CivFirePowerText_GetOthers(hostileAssets.ToList());

            bool yesStandoff;
            if (hostileAssets.Count == 0)
            {
                CombatAssets changeSides = friendlyAssets.Last();
                //_ = friendlyAssets.Remove(changeSides);
                //hostileAssets.Add(changeSides);
                yesStandoff = true;
            }
            else
            {
                yesStandoff = standoff;
            }

            CombatID = combatId;
            RoundNumber = roundNumber;
            IsStandoff = yesStandoff;
            OwnerID = owner.CivID;
            Location = location;
            Assets_Friendly = friendlyAssets ?? throw new ArgumentNullException(nameof(friendlyAssets));
            Assets_Hostile = hostileAssets ?? throw new ArgumentNullException(nameof(hostileAssets));

            //CivName_GetOthers(hostileAssets.ToList());
            //CivFirePowerText_GetOthers(hostileAssets.ToList());

            //GameLog.Core.CombatDetails.DebugFormat("combatId = {0}, roundNumber = {1}, standoff = {2}, " +
            //    "Civilization owner = {3}, location = {4}, friendlyAssetsCount = {5}, hostileAssetsCount = {6}",
            string _text = ""; // _newline; // dummy - please keep
            _text = "Step_3199:; "
                + GameEngine.LocationString(location.ToString())
                + " > cUpda > ### combatId " + combatId
                + " Round " + this.RoundNumber
                + ", standoff= " + standoff
                + ", " + friendlyAssets[0].Owner
                + " = friendly= " + friendlyAssets.Count

                + " vs hostile= " + hostileAssets.Count
                + " = " + hostileAssets[0].Owner
                + " > update for civID= " + owner.CivID
                + " = " + owner.Key + "  << ####################"
                ;
            //if (Write_Combat_Directly) 
            Console.WriteLine(_text);
            _CombatUpdate_Text += _text;
            //GameLog.Core.CombatDetails.DebugFormat(_text);



        }
        #region Properties for total fire power of the friends and Others (hostiles)
        public int FriendlyEmpireStrength
        {
            get
            {
                string _text;
                string _sectorString = "";
                int _friendlyEmpireStrength = 0;

                foreach (CombatAssets fa in Assets_Friendly)
                {
                    Civilization civ = GameContext.Current.Civilizations.First();
                    _sectorString = GameEngine.LocationString(Assets_Friendly.First().Location.ToString());

                    // Update X 25 june 2019 Added this foreach for noncombatships because other empires has it too, i considered the noncombatships weapons to be missing, so i inserted them
                    foreach (CombatUnit ncs in fa.Ships_NonCombat)   // only NonCombat ships 
                    {
                        civ = fa.Ships_NonCombat.First().Owner;
                        // Update X 25 june 2019 Total Strength instead of just Firepower
                        _friendlyEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_friendlyEmpireStrength + ncs.Firepower)
                                + (Convert.ToDouble(ncs.ShieldStrength + ncs.HullStrength)
                                * (1 + (Convert.ToDouble(ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100)))
                                );
                    }

                    foreach (CombatUnit cs in fa.Ships_Combat)   // only combat ships
                    {
                        civ = fa.Ships_Combat.First().Owner;
                        // Update X 25 june 2019 Total Strength instead of just Firepower
                        _friendlyEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_friendlyEmpireStrength + cs.Firepower)
                                + (Convert.ToDouble(cs.ShieldStrength + cs.HullStrength)
                                * (1 + (Convert.ToDouble(cs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100)))
                                );

                        GameLog.Core.CombatDetails.DebugFormat("adding _friendlyEmpireStrength for {0} {1} ({2}) = {3} - in total now {4}",
                             cs.Source.ObjectID, cs.Source.Name, cs.Source.Design, cs.Firepower, _friendlyEmpireStrength);
                    }



                    if (fa.Station != null)
                    {
                        civ = fa.Station.Owner;
                        // Update X 25 june 2019 Total Strenght instead of just Firepower
                        _friendlyEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_friendlyEmpireStrength + fa.Station.Firepower)
                                + Convert.ToDouble(fa.Station.ShieldStrength + fa.Station.HullStrength)
                                );
                        _text = "Step_5566:; "
                            + "adding _friendlyEmpireStrength for" + fa.Station.Name
                            + " - in total now= " + _friendlyEmpireStrength
                            ;
                        Console.WriteLine(_text);
                        //GameLog.Core.CombatDetails.DebugFormat(_text); // fa.Source.Name, fa.Source.Design, _friendlyEmpireStrength);
                    }
                    //Civilization pair = GameContext.Current.Civilizations.First(c => c.Name == "Borg");
                    //_text = _sectorString + " cUpda > Combat Durability Friendly Assets = " + _friendlyEmpireStrength;

                    int _hostStrength = AllHostileEmpireStrength;

                    //_text = "Step_5567:; "
                    //        + "adding _friendlyEmpireStrength for" + fa.Station.Name
                    //        + " - in total now= " + _friendlyEmpireStrength
                    //        ;
                    //Console.WriteLine(_text);
                    GameContext.Current.CivilizationManagers[civ].SitRepEntries.Add(
                        new ReportEntry_CoS(civ, Assets_Friendly.First().Location
                        , _sectorString + " > Combat Durability Friendly Assets = " + _friendlyEmpireStrength
                            + " vs " + _hostStrength
                        , "", "", SitRepPriority.Red));
                }
                //GameContext.Current.CivilizationManagers[pair].SitRepEntries.Add

                return _friendlyEmpireStrength;
            }
        }

        public int AllHostileEmpireStrength
        {
            get
            {
                string _sectorString = "";
                int _allHostileEmpireStrength = 0;

                foreach (CombatAssets ha in Assets_Hostile)
                {
                    Civilization civ = GameContext.Current.Civilizations.First();
                    _sectorString = GameEngine.LocationString(Assets_Hostile.First().Location.ToString());

                    foreach (CombatUnit ncs in ha.Ships_NonCombat)   // only NonCombat ships 
                    {
                        civ = ha.Ships_NonCombat.First().Owner;
                        // Update X 25 june 2019 Total Strenght instead of just Firepower
                        _allHostileEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_allHostileEmpireStrength + ncs.Firepower)
                                + (Convert.ToDouble(ncs.ShieldStrength + ncs.HullStrength)
                                * (1 + (Convert.ToDouble(ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100)))
                                );
                    }

                    foreach (CombatUnit cs in ha.Ships_Combat)   // only combat ships
                    {
                        civ = ha.Ships_Combat.First().Owner;
                        // _allHostileEmpireStrength += _cs.FirePower;
                        // Update X 25 june 2019 Total Strenght instead of just Firepower

                        double _maneuverability = 1;

                        if (cs.Source != null)
                        {
                            _maneuverability = 1 + (Convert.ToDouble(cs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100);
                        }

                        _allHostileEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_allHostileEmpireStrength + cs.Firepower)
                                + (Convert.ToDouble(cs.ShieldStrength + cs.HullStrength)
                                * _maneuverability)
                                );

                        //GameLog.Core.CombatDetails.DebugFormat("adding _hostileEmpireStrength for {0} {1} ({2}) = {3} - in total now {4}",
                        //    _cs.Source.ObjectID, _cs.Source.Name, _cs.Source.Design, _cs.FirePower, _hostileEmpireStrength);
                    }


                    if (ha.Station != null)
                    {
                        civ = ha.Station.Owner;
                        // Update X 25 june 2019 Total Strenght instead of just Firepower
                        //_allHostileEmpireStrength += _ha.Station.FirePower;
                        _allHostileEmpireStrength = Convert.ToInt32(
                                Convert.ToDouble(_allHostileEmpireStrength + ha.Station.Firepower)
                                + Convert.ToDouble(ha.Station.ShieldStrength + ha.Station.HullStrength)
                                );

                        //GameLog.Core.CombatDetails.DebugFormat("adding _hostileEmpireStrength for {0}  - in total now {1}",
                        //    _ha.Station.Name, _hostileEmpireStrength); 
                    }
                    //_text = _sectorString + " cUpda > Combat Durability Hostile Assets = " + _allHostileEmpireStrength;
                    GameContext.Current.CivilizationManagers[civ].SitRepEntries.Add(new ReportEntry_CoS(civ, Assets_Hostile.First().Location
                        , _sectorString + " > Combat Durability Hostile Assets = " + _allHostileEmpireStrength
                        , "", "", SitRepPriority.Red));
                }
                return _allHostileEmpireStrength;
            }
        }
        #endregion

        #region Properties for other civilization insignias
        public string Civ_right_1_Insignia => _civ_right_1_Insignia; // 
        //{
        //    get
        //    {
        //        CombatAssets _asset = Assets_Hostile.FirstOrDefault();
        //        Civilization _civ_owner = _asset.Owner;
        //        string civKey = _asset.Owner.Key;
        //        List<object> civList = new List<object>();
        //        foreach (CombatAssets _ha in Assets_Hostile)
        //        {
        //            civList.Add(_ha.Owner);
        //            _ = civList.Distinct().ToList();
        //        }
        //        _ = civList.Remove(_civ_owner);
        //        _civList = civList.ToList();
        //        return civKey;
        //    }
        //}

        public string Civ_right_2_Insignia => _civ_right_2_Insignia; // CivInsignias_GetOthers();

        public string Civ_right_3_Insignia => _civ_right_3_Insignia; // CivInsignias_GetOthers();

        public string Civ_right_4_Insignia => _civ_right_4_Insignia; // CivInsignias_GetOthers();
        #endregion

        //public string CivInsignias_GetOthers()
        //{
        //    if (_civList.Count > 0)
        //    {
        //        object civ = _civList.FirstOrDefault();
        //        _ = _civList.Remove(civ);
        //        Civilization aCiv = (Civilization)civ;
        //        return aCiv.Key;
        //    }
        //    return "BlackInsignia";
        //}

        #region other Civ name

        public string Civ_right_1_Name => _civ_right_1_Name; // CivName_GetOthers();
        //{
        //    get
        //    { return _
        //        try
        //        {
        //            _civ_right_1_Name = _hostileAssets[0].Owner.ToString();
        //        }
        //        catch
        //        {
        //            _civ_right_1_Name = "xyz";
        //        }
        //        return _civ_right_1_Name;
        //    }
        //}
        //        CombatAssets _h_assets = Assets_Hostile.FirstOrDefault();
        //        string _civ_short_name = _h_assets.Owner.ShortName;
        //        List<string> _civ_name_list = new List<string>();
        //        foreach (CombatAssets _ha in Assets_Hostile)
        //        {
        //            _civ_name_list.Add(_ha.Owner.ShortName);
        //            _ = _civ_name_list.Distinct().ToList();
        //        }
        //        //foreach (var item in _civ_name_list)
        //        //{
        //        ////OtherCivs = _civ_name_list.ToList();
        //        //}
        //        //_ = _civ_name_list.Remove(_civ_short_name);
        //        _civFirePowerList = _civ_name_list.ToList();

        //        //CivFirePowerText_GetOthers(_civ_short_name);


        //        return _civ_name_list[0];
        //    }
        //}

        public string Civ_right_2_Name => _civ_right_2_Name; // CivName_GetOthers();

        public string Civ_right_3_Name => _civ_right_3_Name; // CivName_GetOthers();

        public string Civ_right_4_Name => _civ_right_4_Name; // CivName_GetOthers();
        #endregion

        //public string CivName_GetOthers(List<CombatAssets> _hostileAssets)
        //{
        //    //if (_civFirePowerList.Count > 0)
        //    //{
        //    //this.
        //    //    string _civ_short_name = _civFirePowerList.FirstOrDefault();
        //    List<string> _civNameList = new List<string>();
        //    List<string> _civStatusList = new List<string>();
        //    List<Civilization> _civList = new List<Civilization>();
        //    foreach (var item in _hostileAssets)
        //    {
        //        _civNameList.Add(item.Owner.Name);
        //        _civList.Add(GameContext.Current.Civilizations[item.Owner.CivID]);
        //    }

        //    _civList = _civList.Distinct().ToList();
        //    _civNameList = _civNameList.Distinct().ToList();

        //    foreach (var item in _civList)
        //    {
        //        Diplomat _diplomat = Diplomat.Get(item);
        //        string _status = _diplomat.GetForeignPower(GameContext.Current.Civilizations[item.CivID]).DiplomacyData.Status.ToString();
        //        //ForeignPower _foreignPower = _diplomat.GetForeignPower(item.Owner);

        //        _civStatusList.Add(_status);
        //    }
        //        //_civStatusList = _civStatusList.Distinct().ToList();


        //    _civ_right_1_Name = "";
        //    _civ_right_2_Name = "";
        //    _civ_right_3_Name = "";
        //    _civ_right_4_Name = "";

        //    _civStatus2 = "";
        //    _civStatus3 = "";
        //    _civStatus4 = "";

        //    _civ_right_1_Insignia = "BlackInsignia";
        //    _civ_right_2_Insignia = "BlackInsignia";
        //    _civ_right_3_Insignia = "BlackInsignia";
        //    _civ_right_4_Insignia = "BlackInsignia";

        //    for (int i = 0; i < _civNameList.Count; i++)
        //    {
        //        if (_civNameList[i] != null)
        //        {
        //            if (i == 0) { _civ_right_1_Name = _civNameList[i]; _civ_right_1_Insignia = _civNameList[i]; _civ_right_1_Insignia = _civ_right_1_Insignia.Replace(" ", ""); }
        //            if (i == 1)
        //            {
        //                _civ_right_2_Name = _civNameList[i];
        //                _civ_right_2_Insignia = _civNameList[i]; _civ_right_2_Insignia = _civ_right_2_Insignia.Replace(" ", "");
        //                _civStatus2 = _civStatusList[i-1];
        //                //Civ_right_2_Status = _civStatus2;
        //            }
        //            if (i == 2)
        //            {
        //                _civ_right_3_Name = _civNameList[i];
        //                _civ_right_3_Insignia = _civNameList[i-1]; _civ_right_3_Insignia = _civ_right_3_Insignia.Replace(" ", "");
        //                _civStatus3 = Civ_right_3_Status;
        //            }
        //            if (i == 3)
        //            {
        //                _civ_right_4_Name = _civNameList[i];
        //                _civ_right_4_Insignia = _civNameList[i-1]; _civ_right_4_Insignia = _civ_right_4_Insignia.Replace(" ", "");
        //                _civStatus4 = Civ_right_4_Status;
        //            }
        //        }
        //    }
        //    //_ = _civ_name_list.Remove(_civ_short_name);
        //    //_civFirePowerList = _civNameList.ToList();
        //    //return _civ_short_name;
        //    //}

        //    return null;
        //}

        #region other Civ Status

        public string Civ_right_1_Status
        {
            get
            {
                CombatAssets _asset = Assets_Hostile.FirstOrDefault();
                Civilization _current_owner = _asset.Owner;
                List<Civilization> _civ_owner = new List<Civilization>();
                string _targetCiv1Status = "";

                if (Owner != _asset.Owner)
                {
                    _targetCiv1Status = GameContext.Current.DiplomacyData[Owner, _asset.Owner].Status.ToString();
                    //GameLog.Core.CombatDetails.DebugFormat("Status Target 1: Status = {2} for Owner = {0} vs _others = {1}", 
                    //Owner, _h_assets.Owner, _targetCiv1Status);                    
                }


                //_ = new List<string>();  // list of Status
                foreach (CombatAssets ha in Assets_Hostile)
                {
                    _civ_owner.Add(ha.Owner);
                    _civ_owner = _civ_owner.Distinct().ToList();
                }
                _ = _civ_owner.Remove(_current_owner);

                _civStatusList = _civ_owner.ToList();
                return string.Format(ResourceManager.GetString("COMBAT_STATUS_WORD")) + ": " + ReturnTextOfStatus(_targetCiv1Status);
            }
        }

        //public string Civ_right_2_Status => CivStatus_GetOthers(out string _status);
        public string Civ_right_2_Status
        {
            get
            {
                string _return = "";
                try
                {
                    if (_civList != null && _civList[1] != null)
                    {
                        _return = GameContext.Current.DiplomacyData[Owner, (Civilization)_civList[1]].Status.ToString();
                    }

                }
                catch
                {

                }
                return _return;
            }
        }
        //{
        //    get
        //    {
        //        string _status; 
        //        _status = CivStatus_GetOthers(out _status);
        //        return _status;
        //    }
        //}

        public string Civ_right_3_Status
        {

            get
            {
                string _return = "";
                try
                {
                    if (_civList != null && _civList[2] != null)
                    {
                        _return = GameContext.Current.DiplomacyData[Owner, (Civilization)_civList[2]].Status.ToString();
                    }
                }
                catch
                {

                }
                return _return;
            }
        }
        //public string Civ_right_3_Status => CivStatus_GetOthers(out string _status);

        public string Civ_right_4_Status
        {
            get
            {
                string _return = "";
                try
                {
                    if (_civList != null && _civList[3] != null)
                    {
                        _return = GameContext.Current.DiplomacyData[Owner, (Civilization)_civList[3]].Status.ToString();
                    }
                }
                catch
                {

                }
                return _return;
            }
        }
        //=> _civStatus4;
        //public string Civ_right_4_Status => CivStatus_GetOthers(out string _status);
        #endregion

        public string CivStatus_GetOthers(out string _targetCivStatus)
        {
            string _text = "";
            if (_civStatusList.Count > 0)
            {
                Civilization _current_civ = _civStatusList.FirstOrDefault();
                string _targetCiv1Status = GameContext.Current.DiplomacyData[Owner, _current_civ].Status.ToString();
                //string _targetCivStatusReturn = "";
                List<Civilization> _civ_status_list = new List<Civilization>();
                foreach (Civilization _civ in _civStatusList)
                {
                    _civ_status_list.Add(_civ);
                    _civ_status_list = _civ_status_list.Distinct().ToList();
                }
                _text = "Step_8477:; _targetCiv1Status= " + _targetCiv1Status;

                GameLog.Core.CombatDetails.DebugFormat("_targetCiv1Status = {0}", _targetCiv1Status);
                _ = _civ_status_list.Remove(_current_civ);
                _civ_status_list = _civ_status_list.Distinct().ToList();
                /*string*/
                _targetCivStatus = string.Format(ResourceManager.GetString("COMBAT_STATUS_WORD")) + ": " + ReturnTextOfStatus(_targetCiv1Status);
                return _targetCivStatus;
            }
            _targetCivStatus = ""; string _info = "show nothing if no party there";
            return _targetCivStatus;
        }

        private string ReturnTextOfStatus(string status)
        {
            if (status != "")
            {
                switch ((ForeignPowerStatus)Enum.Parse(typeof(ForeignPowerStatus), status))
                {
                    case ForeignPowerStatus.NoContact:
                        return "First Contact";
                    case ForeignPowerStatus.CounterpartyIsSubjugated:
                        return "Subjugated";
                    case ForeignPowerStatus.AtWar:
                        return "War";
                    case ForeignPowerStatus.CounterpartyIsUnreachable:
                        return "Undefined";
                    default:
                        return status;
                }
            }
            return "";
        }

        #region Properties for civ firepowers

        //public int Civ_right_1_FirePowers => CivFirePower_GetOthers();

        public int Civ_right_1_FirePowers
        {
            get
            {

                CombatAssets asset = Assets_Hostile.FirstOrDefault();
                string civShortName = asset.Owner.ShortName;
                //Dictionary<string, int> civStrengthValues;// = new Dictionary<string, int>();
                //protected Dictionary<string, int>
                //civStrengthValues = new Dictionary<string, int>();
                List<string> civNameList = new List<string>();
                foreach (CombatAssets ha in Assets_Hostile)
                {
                    civNameList.Add(ha.Owner.ShortName);
                    civNameList = civNameList.Distinct().ToList();

                    //if (!civStrengthValues.ContainsKey(_ha.Owner.ShortName))
                    //{
                    //    civStrengthValues.Add(_ha.Owner.ShortName, 0);
                    //}
                }
                _ = civNameList.Remove(civShortName);
                _civShortNameList = civNameList.ToList();

                //foreach (var item in _civ_name_list)
                //{
                //    if (!_civ_name_list.Contains(item))
                //    {
                //        civStrengthValues.Add(item, 0);
                //    }

                //}

                //#pragma warning disable CS0219 // Variable is assigned but its value is never used
                int _otherCivStrength = 0; // this is needed
                                           //#pragma warning restore CS0219 // Variable is assigned but its value is never used
                List<CombatAssets> _otherAssetsLocal = Assets_Hostile.ToList();

                foreach (CombatAssets ha in Assets_Hostile)
                {
                    foreach (CombatUnit _cs in ha.Ships_Combat)   // only combat ships 
                    {
                        if (civShortName == _cs.Owner.ShortName)
                        {
                            _otherCivStrength += CalculateStrength_CombatShip_in_CombatUpdate(_cs);
                            //civStrengthValues[_cs.Owner.ToString()] += CalculateStrength_CombatShip_in_CombatHelper(_cs);

                            _ = _otherAssetsLocal.Remove(ha);
                        }
                    }

                    foreach (CombatUnit ncs in ha.Ships_NonCombat)   // only NonCombat ships 
                    {
                        //civStrengthValues[_ncs.Owner.ToString()] += CalculateStrength_Ship_NonCombat_in_CombatUpdate(_ncs);
                        if (civShortName == ncs.Owner.ShortName)
                        {
                            _otherCivStrength += CalculateStrength_Ship_NonCombat_in_CombatUpdate(ncs);
                            //// UPDATE X 25 June 2019: Do total strength instead of just firepower
                            //_otherCivStrength = Convert.ToInt32(Convert.ToDouble(_otherCivStrength + _ncs.Firepower)
                            //    + (Convert.ToDouble(_ncs.ShieldStrength + _ncs.HullStrength)
                            //    * (1 + (Convert.ToDouble(_ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
                            _ = _otherAssetsLocal.Remove(ha);
                        }
                    }

                    if (ha.Station != null)  //  station
                    {
                        if (civShortName == ha.Station.Owner.ShortName)
                        {
                            //civStrengthValues[_ha.Station.Owner.ToString()] += CalculateStrength_Station_in_CombatUpdate(_ha.Station);
                            _otherCivStrength += ha.Station.Firepower + ha.Station.HullStrength + ha.Station.ShieldStrength;
                            //// UPDATE X 25 June 2019: Do total strenght instead of just firepower
                            //_otherCivStrength += _ha.Station.Firepower + _ha.Station.HullStrength + _ha.Station.ShieldStrength;
                        }
                        _ = _otherAssetsLocal.Remove(ha);
                    }
                }


                //if (Civ_right_2_Name)

                //    _otherCivStrength = civStrengthValues.Where(c => c.Key == Civ_right_1_Name).
                //var _other_civ_strength = civStrengthValues[Civ_right_1_Name].va

                //works
                //_text = "Step_7345:; A _civ with firepower " + _otherCivStrength;
                //if (Write_Combat_Directly) Console.WriteLine(_text);
                //_CombatUpdate_Text += _text;

                //GameLog.Core.CombatDetails.DebugFormat(_text);
                return _otherCivStrength; //.ToString("N0") + " " + string.Format(ResourceManager.GetString("COMBAT_POWER"));
            }
        }


        private int CalculateStrength_Station_in_CombatUpdate(CombatUnit station)
        {
            // UPDATE X 25 June 2019: Do total strenght instead of just firepower
            return station.Firepower + station.HullStrength + station.ShieldStrength;
        }

        private int CalculateStrength_Ship_NonCombat_in_CombatUpdate(CombatUnit ncs)
        {
            // UPDATE X 25 June 2019: Do total strength instead of just firepower
            return Convert.ToInt32(Convert.ToDouble(ncs.Firepower)
                + (Convert.ToDouble(ncs.ShieldStrength + ncs.HullStrength)
                * (1 + (Convert.ToDouble(ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
        }

        private int CalculateStrength_CombatShip_in_CombatUpdate(CombatUnit cs)
        {
            // UPDATE X 25 June 2019: Do total strength instead of just firepower
            return Convert.ToInt32(Convert.ToDouble(cs.Firepower)
                    + (Convert.ToDouble(cs.ShieldStrength + cs.HullStrength)
                    * (1 + (Convert.ToDouble(cs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
        }

        public string Durability_Text => string.Format(ResourceManager.GetString("COMBAT_POWER")) + ": ";
        public string Civ_right_2_FirePower_Text // getting from the int value 
        {
            get
            {
                if (Civ_right_2_Insignia != "BlackInsignia")
                    return Durability_Text + Civ_right_2_FirePowers.ToString();
                else
                    return "";
            }
        }
        public string Civ_right_3_FirePower_Text
        {
            get
            {
                if (Civ_right_3_Insignia != "BlackInsignia")
                    return Durability_Text + Civ_right_3_FirePowers.ToString();
                else
                    return "";
            }
        }
        public string Civ_right_4_FirePower_Text
        {
            get
            {
                if (Civ_right_4_Insignia != "BlackInsignia")
                    return Durability_Text + Civ_right_4_FirePowers.ToString();
                else
                    return "";


            }
        }

        public string Civ_right_1_FirePower_Text => Durability_Text + Civ_right_1_FirePowers.ToString();
        //{
        //    get
        //    {
        //        CombatAssets _h_assets = Assets_Hostile.FirstOrDefault();
        //        string _civ_short_name = _h_assets.Owner.ShortName;
        //        List<string> _civ_name_list = new List<string>();

        //        int _civ1Strength = 0; // this is needed

        //        List<CombatAssets> _otherAssetsLocal = Assets_Hostile.ToList();

        //        foreach (CombatAssets _ha in Assets_Hostile)
        //        {
        //            foreach (CombatUnit _cs in _ha.Ships_Combat)   // only combat ships 
        //            {
        //                if (_civ_short_name == _cs.Owner.ShortName)
        //                {
        //                    _civ1Strength += CalculateStrength_CombatShip_in_CombatHelper(_cs);
        //                    //civStrengthValues[_cs.Owner.ToString()] += CalculateStrength_CombatShip_in_CombatHelper(_cs);

        //                    _ = _otherAssetsLocal.Remove(_ha);
        //                }
        //            }

        //            foreach (CombatUnit _ncs in _ha.Ships_NonCombat)   // only NonCombat ships 
        //            {
        //                //civStrengthValues[_ncs.Owner.ToString()] += CalculateStrength_Ship_NonCombat_in_CombatUpdate(_ncs);
        //                if (_civ_short_name == _ncs.Owner.ShortName)
        //                {
        //                    _civ1Strength += CalculateStrength_Ship_NonCombat_in_CombatUpdate(_ncs);
        //                    //// UPDATE X 25 June 2019: Do total strength instead of just firepower
        //                    //_otherCivStrength = Convert.ToInt32(Convert.ToDouble(_otherCivStrength + _ncs.Firepower)
        //                    //    + (Convert.ToDouble(_ncs.ShieldStrength + _ncs.HullStrength)
        //                    //    * (1 + (Convert.ToDouble(_ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
        //                    _ = _otherAssetsLocal.Remove(_ha);
        //                }
        //            }

        //            if (_ha.Station != null)  //  station
        //            {
        //                if (_civ_short_name == _ha.Station.Owner.ShortName)
        //                {
        //                    //civStrengthValues[_ha.Station.Owner.ToString()] += CalculateStrength_Station_in_CombatUpdate(_ha.Station);
        //                    _civ1Strength += CalculateStrength_Station_in_CombatUpdate(_ha.Station);
        //                    //// UPDATE X 25 June 2019: Do total strenght instead of just firepower
        //                    //_otherCivStrength += _ha.Station.Firepower + _ha.Station.HullStrength + _ha.Station.ShieldStrength;
        //                }
        //                _ = _otherAssetsLocal.Remove(_ha);
        //            }
        //            return string.Format(ResourceManager.GetString("COMBAT_POWER") + ": " + _civ1Strength);
        //        }

        //        //works
        //        //_text = "Step_7345:; A _civ with firepower " + _otherCivStrength;
        //        //if (Write_Combat_Directly) Console.WriteLine(_text);
        //        _CombatUpdate_Text += _text;
        //        //GameLog.Core.CombatDetails.DebugFormat(_text);

        //        return ""; //.ToString("N0") + " " + string.Format(ResourceManager.GetString("COMBAT_POWER"));
        //    }
        //}


        public int Civ_right_2_FirePowers => CivFirePower_GetOthers();

        //public string Civ_right_2_FirePower_Text => CivFirePowerText_GetOthers(Civ_right_2_Name);




        //{
        //    get
        //    {
        //        string val = ResourceManager.GetString("COMBAT_POWER") + ": ";
        //        if (Civ_right_2_FirePowers == 0)
        //            val += "";
        //        else
        //            val += Civ_right_2_FirePowers.ToString();

        //        if (Civ_right_2_Name == null)
        //            val = "";

        //        return val;
        //    }
        //}
        public int Civ_right_3_FirePowers => CivFirePower_GetOthers();

        //public string Civ_right_3_FirePower_Text => CivFirePowerText_GetOthers(Civ_right_3_Name);

        //public string Civ_right_3_FirePower_Text
        //{
        //    get
        //    {
        //        string val = ResourceManager.GetString("COMBAT_POWER") + ": ";
        //        if (Civ_right_3_FirePowers == 0)
        //            val += "";
        //        else
        //            val += Civ_right_3_FirePowers.ToString();

        //        if (Civ_right_3_Name == null)
        //            val = "";

        //        return val;
        //    }
        //}

        public int Civ_right_4_FirePowers => CivFirePower_GetOthers();

        //public string Civ_right_4_FirePower_Text => CivFirePowerText_GetOthers(Civ_right_4_Name);
        //public string Civ_right_4_FirePower_Text
        //{
        //    get
        //    {
        //        string val = ResourceManager.GetString("COMBAT_POWER") + ": ";
        //        if (Civ_right_4_FirePowers == 0)
        //            val += "";
        //        else
        //            val += Civ_right_4_FirePowers.ToString();

        //        if (Civ_right_4_Name == null)
        //            val = "";

        //        return val;
        //    }
        //}
        #endregion of properties for civilizations firepowers

        public int CivFirePower_GetOthers()
        {
            if (_civShortNameList != null && _civShortNameList.Count > 0)
            {
                string _civ_short_name = _civShortNameList.FirstOrDefault();
                List<string> _civ_name_list = new List<string>();
                foreach (string name in _civShortNameList)
                {
                    _civ_name_list.Add(name);
                    _ = _civ_name_list.Distinct().ToList();
                }
                _ = _civ_name_list.Remove(_civ_short_name);
                _civShortNameList = _civ_name_list.ToList();

                int _other_civ_strength = 0;
                List<CombatAssets> _otherAssetsLocal = Assets_Hostile.ToList();

                foreach (CombatAssets _ha in Assets_Hostile)
                {
                    foreach (CombatUnit _cs in _ha.Ships_Combat)   // only combat ships
                    {
                        if (_civ_short_name == _cs.Owner.ShortName)
                        {
                            // UPDATE X 25 June 2019: Do total strength instead of just firepower
                            _other_civ_strength = Convert.ToInt32(Convert.ToDouble(_other_civ_strength + _cs.Firepower)
                                + (Convert.ToDouble(_cs.ShieldStrength + _cs.HullStrength)
                                * (1 + (Convert.ToDouble(_cs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
                            _ = _otherAssetsLocal.Remove(_ha);
                        }
                    }
                    foreach (CombatUnit _ncs in _ha.Ships_NonCombat)   // only NonCombat ships
                    {
                        if (_civ_short_name == _ncs.Owner.ShortName)
                        {
                            // UPDATE X 25 June 2019: Do total strength instead of just firepower
                            _other_civ_strength = Convert.ToInt32(Convert.ToDouble(_other_civ_strength + _ncs.Firepower)
                                + (Convert.ToDouble(_ncs.ShieldStrength + _ncs.HullStrength)
                                * (1 + (Convert.ToDouble(_ncs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
                            _ = _otherAssetsLocal.Remove(_ha);
                        }
                    }

                    if (_ha.Station != null)  //  station
                    {
                        // UPDATE X 25 June 2019: Do total strength instead of just firepower
                        _other_civ_strength = _other_civ_strength + _ha.Station.Firepower + _ha.Station.HullStrength + _ha.Station.ShieldStrength;
                        _ = _otherAssetsLocal.Remove(_ha);
                    }
                }
                GameLog.Core.CombatDetails.DebugFormat("A _civ with CombatPower: {0}", _other_civ_strength);
                return _other_civ_strength; //.ToString("N0") + " " + string.Format(ResourceManager.GetString("COMBAT_POWER"));
            }

            return 0;
        }

        public string TargetCiv1Status(Civilization _us, Civilization _others)
        {
            string _targetCiv1Status = GameContext.Current.DiplomacyData[_us, _others].Status.ToString();
            string _text = "Step_3476:  cUpda Status Target 1:"
                + "; Us = " + _us
                + "; _others = " + _others
                + "; _targetCiv1Status = " + _targetCiv1Status
                ;

            if (Write_Combat_Directly)
            {
                Console.WriteLine(_text);
                _CombatUpdate_Text += _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);            
            }

            return _targetCiv1Status;
        }

        public int CombatID { get; }

        public int RoundNumber { get; }

        public int OwnerID { get; }

        public MapLocation Location { get; }

        public Sector Sector => GameContext.Current.Universe.Map[Location];

        public Civilization Owner => GameContext.Current.Civilizations[OwnerID];

        public IList<CombatAssets> Assets_Friendly { get; }

        public IList<CombatAssets> Assets_Hostile { get; }
        public IList<Civilization> FriendlyCivs { get; }
        public IList<Civilization> OtherCivs { get; }

        public bool IsStandoff { get; }
        public bool CombatUpdate_IsCombatOver // This bool opens and closes the 'close' button and the combat order buttons
        {

            get
            {
                string _text = "";
                //CivName_GetOthers();
                //CivFirePowerText_GetOthers();

                //GetCurrentCivStrength(Assets_Friendly);
                //GetCurrentCivStrength(Assets_Hostile);


                // not here
                //string _text = "Step_3381:; cUpda: > Result ? (this is CombatUpdate_IsCombatOver)";
                //if (Write_Combat_Directly) Console.WriteLine(_text);
                //_CombatUpdate_Text += _text;

                if (IsStandoff)
                {
                    return true;
                }

                if (Assets_Friendly.Count == 0) // || _otherCivStrength == 0)// currentCivStrength == 0)
                {
                    _text = "Step_3391:; cUpda: friendlyAssets (number of involved entities)=; 0"/* + friendlyAssets*/;
                    if (Write_Combat_Directly) Console.WriteLine(_text);
                    _CombatUpdate_Text += _text;
                    //GameLog.Core.CombatDetails.DebugFormat("cUpda: friendlyAssets (number of involved entities)={0}", friendlyAssets);
                    return true;
                }

                if (Assets_Hostile.Count == 0) // && _otherCivStrength == 0)//currentCivStrength == 0)
                {
                    _text = "Step_3397:; cUpda: hostileAssets (number of involved entities)= " /*+ hostileAssets*/
                        + ", hostileAssets = 0"
                        ;
                    if (Write_Combat_Directly) Console.WriteLine(_text);
                    _CombatUpdate_Text += _text;
                    //GameLog.Core.CombatDetails.DebugFormat("cUpda: hostileAssets (number of involved entities)={0}", hostileAssets);
                    return true;
                }

                if (RoundNumber > 1)
                {
                    return true;
                }
                //
                return Assets_Hostile.Count == 0;

                //// CHANGE X
                //int friendlyAssets = 0;
                //int hostileAssets = 0;
                //int currentCivStrength = 0;

                //foreach (CombatAssets _asset in Assets_Friendly)
                //{
                //    if (_asset.HasSurvivingAssets)
                //    {
                //        _text = "Step_3382:; cUpda: friendlyAssets(_assets.Ships_Combat.Count)=; " + _asset.Ships_Combat.Count;
                //        //if (Write_Combat_Directly) Console.WriteLine(_text);
                //        //_CombatUpdate_Text += _text;
                //        //GameLog.Core.CombatDetails.DebugFormat("cUpda: friendlyAssets(_assets.Ships_Combat.Count)={0}", _h_assets.Ships_Combat.Count);
                //        friendlyAssets++;
                //    }
                //    //GameLog.Core.CombatDetails.DebugFormat("calculating empireStrengths for Ship.Owner = {0} and Empire = {1}", _cs.Owner.Key, pair.Owner.Key);
                //    foreach (CombatUnit ship in _asset.Ships_Combat)
                //    {
                //        currentCivStrength += ship.Firepower;
                //        _text = "Step_3383:; cUpda: added Firepower into; " + ship.Owner.Key
                //            + "; for; " + ship.Source.ObjectID
                //            + "; " + ship.Source.Name
                //            + "; " + ship.Source.Design
                //            + "; " + ship.Source.FirePower
                //            ;
                //        if (Write_Combat_Directly) Console.WriteLine(_text); 
                //        _CombatUpdate_Text += _text;
                //        //GameLog.Core.CombatDetails.DebugFormat("added Firepower into {0} for {1} {2} ({3}) = {4}",
                //        //    pair.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                //    }
                //    if (_asset.Station != null)
                //    {
                //        currentCivStrength += _asset.Station.Firepower;
                //        _text = "Step_3385:; cUpda: added Firepower into; " + _asset.Station.Owner.Key
                //                + "; for; " + _asset.Station.Source.ObjectID
                //                + "; " + _asset.Station.Source.Name
                //                + "; " + _asset.Station.Source.Design
                //                + "; " + _asset.Station.Source.FirePower
                //                ;
                //        if (Write_Combat_Directly) Console.WriteLine(_text); 
                //        _CombatUpdate_Text += _text;
                //        //GameLog.Core.CombatDetails.DebugFormat("added Firepower into {0} for {1} {2} ({3}) = {4}",
                //        //    pair.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                //    }
                //}
                //_text = "Step_3388:; cUpda: friendlyAssets(Amount)="
                //        + "; for; " + friendlyAssets
                //        //+ "; " + _otherCivStrength
                //        ;
                ////if (Write_Combat_Directly) Console.WriteLine(_text);
                ////_CombatUpdate_Text += _text;
                ////GameLog.Core.CombatDetails.DebugFormat("cUpda: friendlyAssets(Amount)={0} and _other_civ_strength ={1}", friendlyAssets, _otherCivStrength);




                ////this.Civ_right_1_FirePower_Text

                ////currentCivStrength from Assets_Hostile
                //foreach (CombatAssets _asset in Assets_Hostile)
                //{
                //    if (_asset.HasSurvivingAssets)
                //    {
                //        _text = "Step_3392:; cUpda: hostileAssets(_assets.Ships_Combat.Count)=; " + _asset.Ships_Combat.Count;
                //        if (Write_Combat_Directly) Console.WriteLine(_text); 
                //        _CombatUpdate_Text += _text;
                //        //GameLog.Core.CombatDetails.DebugFormat("cUpda: hostileAssets(_assets.Ships_Combat.Count)={0}", _h_assets.Ships_Combat.Count);
                //        hostileAssets++;
                //    }

                //    foreach (CombatUnit ship in _asset.Ships_Combat)
                //    {
                //        currentCivStrength += ship.Firepower;
                //        _text = "Step_3393:; cUpda: added Firepower into; " + ship.Owner.Key
                //                + "; for; " + ship.Source.ObjectID
                //                + "; " + ship.Source.Name
                //                + "; " + ship.Source.Design
                //                + "; " + ship.Source.FirePower
                //                ;
                //        if (Write_Combat_Directly) Console.WriteLine(_text); 
                //        _CombatUpdate_Text += _text;
                //        //GameLog.Core.CombatDetails.DebugFormat("added Firepower into {0} for {1} {2} ({3}) = {4}",
                //        //    pair.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                //    }

                //    if (_asset.Station != null)
                //    {
                //        currentCivStrength += _asset.Station.Firepower;
                //        _text = "Step_3395:; cUpda: added Firepower into; " + _asset.Station.Owner.Key
                //                + "; for; " + _asset.Station.Source.ObjectID
                //                + "; " + _asset.Station.Source.Name
                //                + "; " + _asset.Station.Source.Design
                //                + "; FirePower=" + _asset.Station.Source.FirePower
                //                ;
                //        if (Write_Combat_Directly) Console.WriteLine(_text); 
                //        _CombatUpdate_Text += _text;
                //    }
                //}

                //if (hostileAssets == 0) // && _otherCivStrength == 0)//currentCivStrength == 0)
                //{
                //    _text = "Step_3397:; cUpda: hostileAssets (number of involved entities)= " + hostileAssets
                //        + ", hostileAssets = 0"
                //        ;
                //    if (Write_Combat_Directly) Console.WriteLine(_text); 
                //    _CombatUpdate_Text += _text;
                //    //GameLog.Core.CombatDetails.DebugFormat("cUpda: hostileAssets (number of involved entities)={0}", hostileAssets);
                //    return true;
                //}

                //if (RoundNumber > 1)
                //{
                //    return true;
                //}
                ////
                //return hostileAssets == 0;
            }
        }

        public bool Write_Combat_Directly { get => true; }

        //}

        private void GetCurrentCivStrength(IList<CombatAssets> _assets)
        {
            //int _assetCount;
            string _text;
            int _currentCivStrength = 0;
            foreach (CombatAssets asset in _assets)
            {
                if (asset.HasSurvivingAssets)
                {
                    _text = "Step_3382:; cUpda: _assets(_assets.Ships_Combat.Count)=; " + asset.Ships_Combat.Count;
                    if (Write_Combat_Directly) Console.WriteLine(_text);
                    _CombatUpdate_Text += _text;
                    //GameLog.Core.CombatDetails.DebugFormat("cUpda: _assets(_assets.Ships_Combat.Count)={0}", _h_assets.Ships_Combat.Count);
                    //_assets++;
                }
                //GameLog.Core.CombatDetails.DebugFormat("calculating empireStrengths for Ship.Owner = {0} and Empire = {1}", _cs.Owner.Key, pair.Owner.Key);
                foreach (CombatUnit ship in asset.Ships_Combat)
                {
                    _currentCivStrength += ship.Firepower;
                    _text = "Step_3383:; cUpda: added Firepower into; " + ship.Owner.Key
                        + "; for; " + ship.Source.ObjectID
                        + "; " + ship.Source.Name
                        + "; " + ship.Source.Design
                        + "; " + ship.Source.Fire_Power_Orbital
                        ;
                    if (Write_Combat_Directly) Console.WriteLine(_text);
                    _CombatUpdate_Text += _text;
                    //GameLog.Core.CombatDetails.DebugFormat("added Firepower into {0} for {1} {2} ({3}) = {4}",
                    //    pair.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                }
                if (asset.Station != null)
                {
                    _currentCivStrength += asset.Station.Firepower;
                    _text = "Step_3385:; cUpda: added Firepower into; " + asset.Station.Owner.Key
                            + "; for; " + asset.Station.Source.ObjectID
                            + "; " + asset.Station.Source.Name
                            + "; " + asset.Station.Source.Design
                            + "; " + asset.Station.Source.Fire_Power_Orbital
                            ;
                    if (Write_Combat_Directly) Console.WriteLine(_text);
                    _CombatUpdate_Text += _text;
                    //GameLog.Core.CombatDetails.DebugFormat("added Firepower into {0} for {1} {2} ({3}) = {4}",
                    //    pair.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                }
            }
            _text = "Step_3389:; cUpda: _assets(Amount)="
                    + "; for; " + _assets.Count
                    //+ "; " + _otherCivStrength
                    ;
            if (Write_Combat_Directly) Console.WriteLine(_text);
            _CombatUpdate_Text += _text;
            //GameLog.Core.CombatDetails.DebugFormat("cUpda: _assets(Amount)={0} and _other_civ_strength ={1}", _assets, _otherCivStrength);
            //if (_assets == 0) // || _otherCivStrength == 0)// currentCivStrength == 0)
            //{
            //    _text = "Step_3391:; cUpda: _assets (number of involved entities)=; " + _assets;
            //    if (Write_Combat_Directly) Console.WriteLine(_text);
            //    _CombatUpdate_Text += _text;
            //    //GameLog.Core.CombatDetails.DebugFormat("cUpda: _assets (number of involved entities)={0}", _assets);
            //    return true;
            //}
            //return _currentCivStrength;
        }
    }
}

