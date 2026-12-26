// File:FleetOrders_All.cs
//
// Copyright (c) 2007 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.

using Supremacy.AI;
using Supremacy.Annotations;
using Supremacy.Collections;
using Supremacy.Diplomacy;
using Supremacy.Economy;
using Supremacy.Entities;
using Supremacy.Game;
using Supremacy.Intelligence;
using Supremacy.Pathfinding;
using Supremacy.Resources;
using Supremacy.Tech;
using Supremacy.Text;
using Supremacy.Types;
using Supremacy.Universe;
using Supremacy.Utility;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Supremacy.Orbitals
{
    [Serializable]
    public static class FleetOrders_All
    {
        //public static readonly EngageOrder EngageOrder;
        public static readonly AssaultSystemOrder AssaultSystemOrder;
        //public static readonly AvoidOrder AvoidOrder;
        public static readonly ScrapShipOrder ScrapShipOrder;
        public static readonly MissionOrder MissionOrder;  // = busy in any kind
        public static readonly IdleOrder IdleOrder;
        public static readonly DefendOrder DefendOrder;
        public static readonly StrandedOrder StrandedOrder;

        public static readonly RedeployNoneOrder RedeployNoneOrder;
        public static readonly RedeploySameOrder RedeploySameOrder;
        public static readonly RedeployAllOrder RedeployAllOrder;

        public static readonly AccumulateLocation_Set_Here_Order AccumulateLocation_Set_Here_Order;
        public static readonly AccumulateLocation_Go_There_Order AccumulateLocation_Go_There_Order;
        public static readonly AccumulateQuitOrder AccumulateQuitOrder;

        public static readonly ColonizeOrder ColonizeOrder;
        // public static readonly RaidOrder RaidOrder;
        public static readonly SabotageOrder SabotageOrder;
        public static readonly InfluenceOrder InfluenceOrder;
        public static readonly MedicalOrder MedicalOrder;
        public static readonly SpyOnOrder SpyOnOrder; // install spy network
        public static readonly TowOrder TowOrder;
        public static readonly WormholeOrder WormholeOrder;
        public static readonly CollectDeuteriumOrder CollectDeuteriumOrder;
        //public static readonly EscortOrder EscortOrder;
        public static readonly BuildStationOrder BuildStationOrder;
        public static readonly ExploreOrder ExploreOrder;
        public static readonly TravelOrder TravelOrder;


        private static readonly List<FleetOrder> _orders;

        //[NonSerialized]
        //public static string _text;


        static FleetOrders_All()
        {
            //EngageOrder = new EngageOrder();
            AssaultSystemOrder = new AssaultSystemOrder();
            //AvoidOrder = new AvoidOrder();
            ScrapShipOrder = new ScrapShipOrder();
            MissionOrder = new MissionOrder();
            IdleOrder = new IdleOrder();
            DefendOrder = new DefendOrder();
            StrandedOrder = new StrandedOrder();
            RedeployNoneOrder = new RedeployNoneOrder();
            RedeploySameOrder = new RedeploySameOrder();
            RedeployAllOrder = new RedeployAllOrder();

            ColonizeOrder = new ColonizeOrder();
            // RaidOrder = new RaidOrder();
            SabotageOrder = new SabotageOrder();
            InfluenceOrder = new InfluenceOrder();
            MedicalOrder = new MedicalOrder();
            SpyOnOrder = new SpyOnOrder();
            TowOrder = new TowOrder();
            WormholeOrder = new WormholeOrder();
            CollectDeuteriumOrder = new CollectDeuteriumOrder();
            //EscortOrder = new EscortOrder();
            BuildStationOrder = new BuildStationOrder();
            ExploreOrder = new ExploreOrder();
            TravelOrder = new TravelOrder();
            AccumulateLocation_Set_Here_Order = new AccumulateLocation_Set_Here_Order();
            AccumulateLocation_Go_There_Order = new AccumulateLocation_Go_There_Order();
            AccumulateQuitOrder = new AccumulateQuitOrder();


            _orders = new List<FleetOrder>  // defines sorting
                      {
                          //EngageOrder,
                          //AvoidOrder,
                          ExploreOrder,
                          TravelOrder,
                          ColonizeOrder,
                          BuildStationOrder,
                          SabotageOrder,
                          InfluenceOrder,
                          MedicalOrder,
                          SpyOnOrder, // install spy network
                          WormholeOrder,
                          CollectDeuteriumOrder,
                          AssaultSystemOrder,

                          // no action, just showing 'a status'
                          MissionOrder,
                          IdleOrder,
                          DefendOrder,
                          StrandedOrder,

                          // Redeploy
                          RedeployNoneOrder,
                          RedeploySameOrder,
                          RedeployAllOrder,

                          AccumulateLocation_Set_Here_Order,
                          AccumulateLocation_Go_There_Order,
                          AccumulateQuitOrder,

                          ScrapShipOrder,


                          //RaidOrder,

                          //TowOrder,

                          // EscortOrder, // this is done in UnitAI by adding escort to fleet as non combat ships (fleet) get order to leave home _system



                      };

        }

        public static ICollection<FleetOrder> GetAvailableOrders(Fleet fleet)
        {
            return _orders.Where(o => o.CanAssignOrder(fleet)).Select(o => o.Create()).ToList();
        }
    }

    #region Engage Order
    [Serializable]
    public sealed class EngageOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_ENGAGE");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_ENGAGE");

        public override bool IsValidOrder(Fleet fleet)
        {
            return base.IsValidOrder(fleet) && fleet.IsCombatant;
        }

        public override FleetOrder Create()
        {
            return new EngageOrder();
        }
    }
    #endregion

    #region Assault System Order
    [Serializable]
    public sealed class AssaultSystemOrder : FleetOrder
    {
        public override string OrderName => LocalizedTextDatabase.Instance.GetString(typeof(AssaultSystemOrder), "Description");
        //             get { return ResourceManager.GetString("SYSTEM_ASSAULT_DESCRIPTION"); }
        //             get { return LocalizedTextDatabase.Instance.GetString(typeof(AssaultSystemOrder), "Description"); }

        public override string Status
        {
            get
            {
                string statusFormat = LocalizedTextDatabase.Instance.GetString(typeof(AssaultSystemOrder), "StatusFormat");

                //GameLog.Core.Combat.DebugFormat("getting Status of Assault System");

                //var statusFormat = ResourceManager.GetString("SYSTEM_ASSAULT_STATUS_FORMAT");
                if (statusFormat == null)
                {
                    return OrderName;
                }

                Fleet fleet = Fleet;
                string sector = fleet?.Sector.Name;  // checking for Sector existing and Name

                //GameLog.Core.Combat.DebugFormat("getting Status of Assault System...returning {0}", string.Format(statusFormat, sector));
                return string.Format(statusFormat, sector);
            }
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            //GameLog.Core.Combat.DebugFormat("Is AssaultSystem a valid order - beginning to check..."); 
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            //if (!fleet.HasTroopTransports)
            //{
            //    return false;
            //}

            StarSystem system = GameContext.Current.Universe.Map[fleet.Location].System;
            if (system == null || !system.IsInhabited)
            {
                return false;
            }
            //GameLog.Core.Combat.DebugFormat("Is AssaultSystem a valid order - check mostly done...");

            //GameLog.Core.Combat.DebugFormat("Is AssaultSystem a valid order - returning {0}", DiplomacyHelper.Status_AtWar(_system.Colony.Owner, fleet.Owner));
            return DiplomacyHelper.Status_AtWar(system.Colony.Owner, fleet.Owner);
        }

        public override FleetOrder Create()
        {
            return new AssaultSystemOrder();
        }
    }
    #endregion

    #region AvoidOrder
    //[Serializable]
    //public sealed class AvoidOrder : FleetOrder
    //{
    //    public override string OrderName => ResourceManager.GetString("FLEET_ORDER_AVOID");
    //    public override string Status => ResourceManager.GetString("FLEET_ORDER_AVOID");
    //    //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_AVOID"), Status);
    //    public override string TaskForceStatusText => TaskForceStatusText;
    //    public override bool WillEngageHostiles => false;
    //    public override FleetOrder Create()
    //    {
    //        return new AvoidOrder();
    //    }
    //}
    #endregion AvoidOrder

    #region IdleOrder
    [Serializable]
    public sealed class IdleOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_IDLE");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_IDLE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_IDLE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new IdleOrder();
        }
        protected internal override void OnTurnBeginning()   // IdleOrder
        {
            base.OnTurnBeginning(); // Redeploy_NONE_Order

            List<Ship> _listOfShips = new List<Ship>();

            if (Fleet != null)
            {
                _listOfShips = Fleet.Ships.ToList();

                if (/*!Fleet.Owner.IsHuman && */Fleet.Ships.Count > 1)
                {
                    foreach (Ship ship in _listOfShips)
                    {
                        ship.CreateFleet();
                    }
                }
            }
        }
    }
    #endregion IdleOrder

    #region MissionOrder // Busy in any kind
    [Serializable]
    public sealed class MissionOrder : FleetOrder // Busy in any kind
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_MISSION");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_MISSION");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_MISSION"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new MissionOrder();
        }
    }
    #endregion MissionOrder

    #region StrandedOrder
    [Serializable]
    public sealed class StrandedOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_STRANDED");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_STRANDED");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_STRANDED"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new StrandedOrder();
        }
    }
    #endregion StrandedOrder

    #region RedeployNoneOrder
    [Serializable]
    public sealed class RedeployNoneOrder : FleetOrder
    {
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_NONE");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_NONE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_REDEPLOY_NONE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new RedeployNoneOrder();
        }
        public override bool IsValidOrder(Fleet fleet)
        {
            _text += _text;  // dummy > just keep

            //_text = "ShipOrder 'RedeployNoneOrder' is turned off due to not working yet";
            //Console.WriteLine(_text);
            //GameLog.Core.Production.DebugFormat(_text);
            //return false;

            //if (!base.IsValidOrder(fleet))
            //{
            //    return false;
            //}

            //if (fleet.Sector.System == null)
            //{
            //    return false;
            //}

            if (fleet.Ships.Count < 2)
            {
                return false;
            }

            if (fleet.Owner != null)
            {
                foreach (var item in fleet.Sector.GetFleets())
                {
                    if (fleet.Owner == item.Owner)
                        return true;
                }

                //return false;
            }

            //if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            //{
            //    return false;
            //}

            return true;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()   // RedeployNoneOrder
        {
            base.OnTurnBeginning(); // Redeploy_NONE_Order

            List<Ship> listOfShips = Fleet.Ships.ToList();

            if (Fleet.Ships.Count > 1)
            {
                foreach (Ship ship in listOfShips)
                {
                    ship.CreateFleet();
                }
            }
        }
    }
    #endregion RedeployNoneOrder

    #region RedeploySameOrder  
    [Serializable]
    public sealed class RedeploySameOrder : FleetOrder // Same Type = e.g. all the transport ships
    {
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_SAME");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_SAME");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_REDEPLOY_SAME"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new RedeploySameOrder();
        }
        public override bool IsValidOrder(Fleet fleet)  // RedeploySame
        {
            //_text = "ShipOrder 'RedeploySameOrder' is turned off due to not working yet";
            //Console.WriteLine(_text);

            //GameLog.Core.Production.DebugFormat(_text);
            //return false;

            List<Fleet> fleets = fleet.Sector.GetFleets()
                //.Where(f => f.s != null)
                .ToList();

            if (fleets.Count < 2)
                return false;

            //Fleet fleet = Fleet;
            ShipType type = ShipType.StrikeCruiser; // dummy, rarely used
            try
            {
                if (fleet != null && fleet.Ships[0] != null)
                    type = fleet.Ships[0].ShipType;
            }
            catch { }

            List<Fleet> fleetsSameType = fleets
                .Where(f => f.Ships.Any(o => o.ShipType == type))
                .ToList();

            int howMany = 0;
            foreach (var item in fleetsSameType)
            {
                if (item.Order/*.OrderName*/ == FleetOrders_All.RedeploySameOrder/*.OrderName*/
                    || item.Order == FleetOrders_All.RedeployAllOrder
                    || item.Order == FleetOrders_All.RedeployNoneOrder)
                    howMany += 1;
            }
            if (howMany > 0)
                return false;

            if (fleet.Owner != null)
            {
                foreach (var item in fleets)
                {
                    if (fleet.Owner == item.Owner)
                        return true;
                }

                //return false;
            }

            //if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            //{
            //    return false;
            //}

            return false;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()  // RedeploySameOrder
        {
            base.OnTurnBeginning();

            Fleet fleet = Fleet;
            ShipType type = ShipType.StrikeCruiser; // dummy, rarely used


            try
            {
                if (fleet != null && fleet.Ships[0] != null)
                    type = fleet.Ships[0].ShipType;
            }
            catch { }

            List<Fleet> fleets = fleet.Sector.GetFleets().ToList();

            foreach (Fleet aFeet in fleets)
            {
                Ship ship = aFeet.Ships.Last();
                MapLocation location = ship.Location;
                //aFeet.RemoveShip(ship);
                if (ship.ShipType == type)
                {
                    //fleet.AddShip(ship);  // redeploysame
                    fleet.Location = location;

                    _text = "RedeploySame:;"
                    + "Fleet; " + ship.Name
                    + " Ship:;" + ship.ObjectID
                    ;
                    Console.WriteLine(_text);
                }
            }
            //fleet.Order = FleetOrders_All.IdleOrder;
        }
    }
    #endregion RedeploySameOrder

    #region RedeployAllOrder  
    [Serializable]
    public sealed class RedeployAllOrder : FleetOrder // all = all own ships in the sector
    {
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_ALL");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_REDEPLOY_ALL");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_REDEPLOY_ALL"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new RedeployAllOrder();
        }
        public override bool IsValidOrder(Fleet fleet)
        {
            //_text = "ShipOrder 'RedeployAllOrder' is turned off due to not working yet";
            //Console.WriteLine(_text);

            //GameLog.Core.Production.DebugFormat(_text);
            //return false;

            List<Fleet> fleets = fleet.Sector.GetFleets().ToList();

            if (fleets.Count < 2)
                return false;

            if (fleet.Owner != null)
            {
                foreach (var item in fleets)
                {
                    if (fleet.Owner == item.Owner)
                        return true;
                }

                //return false;
            }

            //if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            //{
            //    return false;
            //}

            return false;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()  // RedeployAllOrder
        {
            base.OnTurnBeginning();

            Fleet fleet = Fleet;
            //ShipType type = fleet.Ships[0].ShipType;

            List<Fleet> fleets = fleet.Sector.GetFleets().ToList();

            foreach (Fleet aFeet in fleets)
            {
                Ship ship = aFeet.Ships.Last();
                MapLocation location = ship.Location;

                //fleet.AddShip(ship); // redeployALL
                fleet.Location = location;

                // works
                _text = "Step_5555:; RedeployAll is done for:;"
                + "Fleet; " + ship.Name
                + " Ship:;" + ship.ObjectID
                ;
                Console.WriteLine(_text);

            }
            //fleet.Order = FleetOrders_All.IdleOrder;
        }
    }
    #endregion RedeployAllOrder


    #region AccumulateLocation_Set_Here
    [Serializable]
    public sealed class AccumulateLocation_Set_Here_Order : FleetOrder // all = all own ships in the sector
    {
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_SET_HERE");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_SET_HERE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_SET_HERE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            if (Fleet == null)
                return new AccumulateLocation_Set_Here_Order();

            Fleet fleet = Fleet;
            MapLocation _accumulateLocation = GameContext.Current.CivilizationManagers[fleet.Owner].AccumulateLocation;

            if (Fleet == null)
            {
                _text = "Step_3782:; AccumulateLocation_Set_Here_Order for:"
                    //+ ";Fleet; " + fleet.Name
                    //+ " ;Ship:;" + fleet.ObjectID
                    + " ; > Fleet was null (unsolved)"
                    ;
                Console.WriteLine(_text);
                return new AccumulateLocation_Set_Here_Order();
            }
            else
            {
                _text = "Step_3783:; AccumulateLocation_Set_Here_Order for:"
                    //+ ";Fleet; " + fleet.Name
                    //+ " ;Ship:;" + fleet.ObjectID
                    + " ; > Fleet was NOT null :-)"
                    ;
                Console.WriteLine(_text);
                GameContext.Current.CivilizationManagers[fleet.Owner].AccumulateLocation = fleet.Location;
                //GameContext.Current.CivilizationManagers[fleet.Owner].AccumulateLocation 
            }




            ////GameContext.Current.CivilizationManagers[fleet.Owner].AccumulateLocation = 
            //CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            //civM.AccumulateLocation = fleet.Location;
            //civM.AccumulateSector = new Sector(fleet.Location);
            //_text = "Step_3765:; AccumulateLocation_Set_Here_Order for:"
            //        + ";Fleet; " + fleet.Name
            //        + " ;Ship:;" + fleet.ObjectID
            //        + " ;to:;" + civM.AccumulateLocation
            //        + " ;=;" + civM.AccumulateSector.ToString()
            //        ;
            //Console.WriteLine(_text);

            if (fleet != null)
                SetAccumulatePlace();

            return new AccumulateLocation_Set_Here_Order();
        }

        //private void AccumulateLocation_Set_Here_Order()
        //{

        //}

        private void SetAccumulatePlace()
        {
            if (Fleet == null)
                return;
            Fleet fleet = Fleet;
            //if (fleet)
            CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            civM.AccumulateLocation = fleet.Location;
            civM.AccumulateSector = new Sector(fleet.Location);
            _text = "Step_3765:; AccumulateLocation_* Set *_Here_Order to "
                    + " ;to:;" + civM.AccumulateLocation
                    + " ;=;" + civM.AccumulateSector.ToString()
                    + ";from Fleet; " + fleet.Name
                    + " ;Ship:;" + fleet.ObjectID

                    ;
            Console.WriteLine(_text);
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            //if (!base.IsValidOrder(fleet))
            //{
            //    return false;
            //}
            //if (fleet.Sector.System == null)
            //{
            //    return false;
            //}
            //if (fleet.Sector.System.Colony == null)
            //{
            //    return false;
            //}
            //if (fleet.Sector.System.Colony.Health.CurrentValue == 100)
            //{
            //    return false;
            //}
            return true;
            //_text = "ShipOrder 'AccumulateLocation_Set_Here_Order' is turned off due to not working yet";
            //Console.WriteLine(_text);

            //GameLog.Core.Production.DebugFormat(_text);
            //return false;

            //List<Fleet> _fleets = fleet.Sector.GetFleets().ToList();

            //if (_fleets.Count < 2)
            //    return false;

            //if (fleet.Owner != null)
            //{
            //    foreach (var item in _fleets)
            //    {
            //        if (fleet.Owner == item.Owner)
            //            return true;
            //    }

            //    //return false;
            //}

            //if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            //{
            //    return false;
            //}

            //return true;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()  // AccumulateLocation_Set_Here_Order
        {
            if (Fleet == null)
                return;

            base.OnTurnBeginning();

            Fleet fleet = Fleet;
            //CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            //civM.AccumulateLocation = fleet.Location;
            //_text = "Step_3765:; AccumulateLocation_Set_Here_Order for:"
            //    + ";Fleet; " + fleet.Name
            //    + " ;Ship:;" + fleet.ObjectID
            //    ;
            //Console.WriteLine(_text);
            //}
            Fleet.Order = FleetOrders_All.AccumulateLocation_Go_There_Order;

            SetAccumulatePlace();

            //ShipType type = fleet.Ships[0].ShipType;

            //List<Fleet> _fleets = fleet.Sector.GetFleets().ToList();

            //foreach (Fleet aFeet in _fleets)
            //{
            //    Ship ship = aFeet.Ships.Last();
            //    MapLocation location = ship.Location;
            //    //aFeet.RemoveShip(ship);
            //    //if (ship.ShipType == type)
            //    //{
            //    fleet.AddShip(ship);
            //    fleet.Location = location;

            //    _text = "Step_3765:; AccumulateLocation_Set_Here_Order for:"
            //    + ";Fleet; " + ship.Name
            //    + " ;Ship:;" + ship.ObjectID
            //    ;
            //    Console.WriteLine(_text);
            //    //}
            //    fleet.Order = FleetOrders_All.AccumulateLocation_Go_There_Order;
            //}
            //fleet.Order = FleetOrders_All.AccumulateLocation_Set_Here_Order;
        }

        protected internal override void OnTurnEnding()  // AccumulateLocation_Set_Here_Order
        {
            if (Fleet == null)
                return;

            base.OnTurnEnding();

            Fleet fleet = Fleet;
            //CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            //civM.AccumulateLocation = fleet.Location;
            //_text = "Step_3765:; AccumulateLocation_Set_Here_Order for:"
            //    + ";Fleet; " + fleet.Name
            //    + " ;Ship:;" + fleet.ObjectID
            //    ;
            //Console.WriteLine(_text);
            //}
            Fleet.SetOrder(new AccumulateLocation_Go_There_Order());

            //ShipType type = fleet.Ships[0].ShipType;

            //List<Fleet> _fleets = fleet.Sector.GetFleets().ToList();

            //foreach (Fleet aFeet in _fleets)
            //{
            //    Ship ship = aFeet.Ships.Last();
            //    MapLocation location = ship.Location;
            //    //aFeet.RemoveShip(ship);
            //    //if (ship.ShipType == type)
            //    //{
            //    fleet.AddShip(ship);
            //    fleet.Location = location;

            //    _text = "Step_3765:; AccumulateLocation_Set_Here_Order for:"
            //    + ";Fleet; " + ship.Name
            //    + " ;Ship:;" + ship.ObjectID
            //    ;
            //    Console.WriteLine(_text);
            //    //}
            //    fleet.Order = FleetOrders_All.AccumulateLocation_Go_There_Order;
            //}
            //fleet.Order = FleetOrders_All.AccumulateLocation_Set_Here_Order;
        }
    }
    #endregion AccumulateLocation_Set_Here

    #region AccumulateLocation_Go_There
    [Serializable]
    public sealed class AccumulateLocation_Go_There_Order : FleetOrder // all = all own ships in the sector
    {
        private string _text = "";

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_GO_THERE");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_GO_THERE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_GO_THERE")/*, Status*/);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            //Fleet.SetRoute = Fleet.SetRoute(AStar.FindPath(Fleet, PathOptions.SafeTerritory, _deathStars, new List<Sector> { accumulateSector }));
            return new AccumulateLocation_Go_There_Order();
        }
        public override bool IsValidOrder(Fleet fleet)
        {
            if (fleet == null)
                return false;

            //_text += _text;  // dummy > just keep

            //_text = "ShipOrder 'AccumulateLocation_Go_There_Order' is turned off due to not working yet";
            //Console.WriteLine(_text);

            //GameLog.Core.Production.DebugFormat(_text);
            //return false;

            return true;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()  // AccumulateLocation_Go_There_Order
        {
            if (Fleet == null)
                return;

            base.OnTurnBeginning();

            Fleet fleet = Fleet;
            CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            IEnumerable<Sector> _deathStars = GameContext.Current.Universe.FindStarType<Sector>(StarType.BlackHole).ToList()
                .Concat(GameContext.Current.Universe.FindStarType<Sector>(StarType.NeutronStar).ToList());

            MapLocation accumulateLocation = new MapLocation(civM.AccumulateLocation.X, civM.AccumulateLocation.Y);
            //accumulateLocation.X = civM.AccumulateLocation.X;
            //accumulateLocation.Y = civM.AccumulateLocation.X;
            Sector accumulateSector = new Sector(accumulateLocation);


            fleet.SetRoute(AStar.FindPath(fleet, PathOptions.SafeTerritory, _deathStars, new List<Sector> { accumulateSector }));
            //ShipType type = fleet.Ships[0].ShipType;
            fleet.Order = FleetOrders_All.AccumulateLocation_Go_There_Order;
            //fleet.Activity = UnitActivity.Mission;

            List<Fleet> fleets = fleet.Sector.GetFleets().ToList();

            foreach (Fleet aFeet in fleets)
            {
                if (aFeet.Ships == null)
                {
                    continue;
                }
                Ship ship = aFeet.Ships.Last();
                MapLocation location = ship.Location;
                //aFeet.RemoveShip(ship);
                //if (ship.ShipType == type)
                //{
                //fleet.AddShip(ship);
                fleet.Location = location;


                _text = "Step_3766:; " + GameEngine.LocationString(fleet.Location.ToString())
                        + " ; " + ship.ObjectID
                        + "; " + ship.Name
                        + "; " + ship.Design
                        + " > go to AccumulateLocation= " + civM.AccumulateLocation
                        ;
                //Console.WriteLine(_text);
                //}
            }

        }
    }
    #endregion AccumulateLocation_Go_There

    #region AccumulateQuitOrder  
    [Serializable]
    public sealed class AccumulateQuitOrder : FleetOrder // all = all own ships in the sector
    {
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_QUIT");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_QUIT");

        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_ACCUMULATE_QUIT"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override FleetOrder Create()
        {
            return new AccumulateQuitOrder();
        }
        public override bool IsValidOrder(Fleet fleet)  // AccumulateQuitOrder
        {

            return true;

            //CivilizationManager civM = GameContext.Current.CivilizationManagers[fleet.Owner];

            //MapLocation null_location = new MapLocation(99, 99);

            //if (civM.AccumulateLocation != null && civM.AccumulateLocation != null_location)
            //{
            //    MapLocation null_location = new MapLocation(99,99);
            //    civM.AccumulateLocation = null_location;
            //    civM.AccumulateLocation = fleet.Location;
            //}

            //civM.AccumulateLocation = fleet.Location;
            //_text = "ShipOrder 'AccumulateQuitOrder' is turned off due to not working yet";
            //Console.WriteLine(_text);

            //GameLog.Core.Production.DebugFormat(_text);

            //List<Fleet> _fleets = fleet.Sector.GetFleets().ToList();

            //if (_fleets.Count < 2)
            //    return false;

            //if (fleet.Owner != null)
            //{
            //    foreach (var item in _fleets)
            //    {
            //        if (fleet.Owner == item.Owner)
            //            return true;
            //    }

            //    return false;
            //}

            //if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            //{
            //    return false;
            //}

            //return false;  // to be done: coding !!
        }
        protected internal override void OnTurnBeginning()  // AccumulateQuitOrder
        {
            base.OnTurnBeginning();

            Fleet fleet = Fleet;
            //ShipType type = fleet.Ships[0].ShipType;

            List<Fleet> fleets = fleet.Sector.GetFleets().ToList();

            foreach (Fleet aFeet in fleets)
            {
                Ship ship = aFeet.Ships.Last();
                MapLocation location = ship.Location;
                //aFeet.RemoveShip(ship);
                //if (ship.ShipType == type)
                //{
                //fleet.AddShip(ship); // AccumulateQuit
                fleet.Location = location;

                _text = "AccumulateQuit:;"
                + "Fleet; " + ship.Name
                + " Ship:;" + ship.ObjectID
                ;
                Console.WriteLine(_text);
                //}
            }
            //fleet.Order = FleetOrders_All.IdleOrder;
        }
    }
    #endregion AccumulateQuitOrder


    #region DefendOrder
    [Serializable]
    public sealed class DefendOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_DEFEND");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_DEFEND");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_DEFEND"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => true;
        public override FleetOrder Create()
        {
            return new DefendOrder();
        }
    }
    #endregion IdleOrder

    #region ColonizeOrder

    [Serializable]
    public sealed class ColonizeOrder : FleetOrder
    {
        private readonly bool _isComplete;
        private string _text;
        private string _detailText;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_COLONIZE");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_COLONIZE");
        public new string TaskForceStatusText => GetTaskForceStatusText();

        public override FleetOrder Create()
        {
            return new ColonizeOrder();
        }

        public override bool IsComplete => _isComplete;

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public ColonizeOrder()
        {
            _isComplete = false;
        }

        private Ship FindBestColonyShip()
        {
            Ship bestShip = null;
            foreach (Ship ship in Fleet.Ships)
            {
                if (ship.ShipType == ShipType.Colony)
                {
                    if ((bestShip == null)
                        || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
                    {
                        bestShip = ship;
                    }
                }
            }
            return bestShip;
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (fleet.Sector.System == null)
            {
                return false;
            }

            if (fleet.Sector.System.HasColony)
            {
                return false;
            }

            if (fleet.Sector.IsOwned && (fleet.Sector.Owner != fleet.Owner))
            {
                return false;
            }

            if (!fleet.Sector.System.IsHabitable(fleet.Owner.Race))
            {
                return false;
            }

            if (!fleet.Ships.Any(s => s.ShipType == ShipType.Colony))
            {
                return false;
            }

            return true;
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();
            if (_isComplete)
            {
                return;
            }

            Ship colonyShip = FindBestColonyShip();
            if (colonyShip == null)
            {
                return;
            }

            if (Fleet.Sector.System != null && Fleet.Sector.System.HasColony)
            {
                return;
            }

            // DoColonize = new colony
            Colony colony = new Colony(Fleet.Sector.System, Fleet.Owner.Race);
            CivilizationManager _civM = GameContext.Current.CivilizationManagers[Fleet.Owner];

            colony.ObjectID = GameContext.Current.GenerateID();
            colony.Population.BaseValue = colonyShip.ShipDesign.WorkCapacity; // population on new colony
            colony.Population.Reset();
            colony.Name = Fleet.Sector.System.Name;
            colony.Owner = Fleet.Owner;

            Fleet.Sector.System.Owner = Fleet.Owner;
            Fleet.Sector.System.Colony = colony;

            GameContext.Current.Universe.Objects.Add(colony);
            _civM.Colonies.Add(colony);
            colony.Morale.BaseValue = _civM.Civilization.BaseMoraleLevel;

            colony.Morale.Reset();

            ColonyBuilder.Build(colony);

            _civM.MapData.SetScanned(colony.Location, true, 1);
            _civM.ApplyMoraleEvent(MoraleEvent.ColonizeSystem, Fleet.Sector.System.Location);

            _text = string.Format(ResourceManager.GetString("SITREP_NEW_COLONY_ESTABLISHED_HEADER"), colony.Name, GameEngine.LocationString(colony.Location.ToString()));
            _detailText = string.Format(ResourceManager.GetString("SITREP_NEW_COLONY_ESTABLISHED_DETAIL"), colony.Name, GameEngine.LocationString(colony.Location.ToString()));
            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(Fleet.Owner, colony, _text, _detailText, "GeneralEvents/NewColonyEstablished.png", SitRepPriority.Blue));
            //_civM.SitRepEntries.Add(new NewColonySitRepEntry(Fleet.Owner, colony));

            _ = GameContext.Current.Universe.Destroy(colonyShip);
        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (!Fleet.Route.IsEmpty)
            {
                Fleet.Route = TravelRoute.Empty;
            }
        }
    }

    #endregion

    #region MedicalOrder
    [Serializable]
    public sealed class MedicalOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_MEDICAL");
        public override string Status => ResourceManager.GetString("FLEET_ORDER_MEDICAL");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_MEDICAL"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override FleetOrder Create()
        {
            return new MedicalOrder();
        }
        public override bool IsCancelledOnMove => true;
        public override bool IsCancelledOnRouteChange => true;
        public override bool IsRouteCancelledOnAssign => true;
        public override bool WillEngageHostiles => false;
        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }
            if (fleet.Sector.System == null)
            {
                return false;
            }
            //if (fleet.Sector.System.Colony == null)
            //{
            //    return false;
            //}
            //if (fleet.Sector.System.Colony.Health.CurrentValue == 100)
            //{
            //    return false;
            //}
            return fleet.Ships.Any(s => s.ShipType == ShipType.Medical);
        }

        protected internal override void OnTurnEnding()  // MedicalOrder
        {
            string _text;
            //Medicate the colony --- // PopulationHealth is a percent value !!  
            // healthAdjustment is also a percent valuee.g. 80% * 1,3= 104% 
            // PopHealth = 0.16 (not 16)
            //int helpByShip = Fleet.Ships.Where(s => s.ShipType == ShipType.Medical).Sum(s => s.ShipDesign.PopulationHealth);

            int _delta_trust = 5;
            int _delta_regard = 8;
            int oldHealth = 0;
            float healthAdjustment = 0f;

            if (Fleet is null)
            { _text = "do nothing"; }
            else
            {
                Colony colony = Fleet.Sector.System.Colony;
                oldHealth = colony.Health.CurrentValue;
                if (oldHealth > 98)
                {
                    goto Skip_Help;
                }
                healthAdjustment = 1.01f + (Fleet.Ships.Where(s => s.ShipType == ShipType.Medical).Sum(s => s.ShipDesign.PopulationHealth) / 2);
                //healthAdjustment = helpByShip / 10;
                if (healthAdjustment > 1.24f)
                {
                    healthAdjustment = 1.24f;
                }

                if (healthAdjustment < 1.10f)
                {
                    healthAdjustment = 1.10f;
                }


                if (Fleet.Sector.System.Colony is null)
                { _text = "do nothing"; }
                else if (Fleet.Ships.Any(s => s.ShipType == ShipType.Medical))
                {
                    _ = Fleet.Sector.System.Colony.Health.AdjustCurrent(1); // at least 1
                    Fleet.Sector.System.Colony.Health.UpdateAndReset();
                    _ = Fleet.Sector.System.Colony.Health.AdjustCurrent(healthAdjustment);
                    Fleet.Sector.System.Colony.Health.UpdateAndReset();

                    //301 RSE Torvath 1(Medical Ship I Torvath Class) doing Medical help at Romulus(13, 13): value adjusted = 1,08 %, new = 92(old = 86)
                    _text = "Step_3987:; " + Fleet.Sector.System.Colony.Location
                        + " " + Fleet.Sector.System.Colony.Name
                        + " > " /*+ Fleet.ObjectID*/
                        + " " + Fleet.Name + " (" + Fleet.ClassName + ") doing Medical help: value adjusted ="
                        //+ " " + ": value adjusted ="
                        + " " + healthAdjustment + "%, new ="
                        + " " + Fleet.Sector.System.Colony.Health.CurrentValue
                        + " " + "(old=" + oldHealth + ")";

                    Console.WriteLine(_text);
                    //GameLog.Core.ColoniesDetails.DebugFormat(_text);
                    //GameLog.Core.Colonies.DebugFormat("{0} (# {1} {2}) doing Medical help at {3} ({4} at {5}): value adjusted = {6}%, new = {7}"
                    //    , Fleet.Name, Fleet.ObjectID, Fleet.Ships.FirstOrDefault().ShipDesign.Name
                    //    , Fleet.Sector.System.Colony.Name, Fleet.Sector.System.Colony.ObjectID, Fleet.Sector.System.Colony.Location
                    //    , healthAdjustment, Fleet.Sector.System.Colony.Health.CurrentValue);

                    _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > * " + Fleet.Name
                        + " * (our Medical Ship) provided help: health before: " + oldHealth
                        + " > new: " + Fleet.Sector.System.Colony.Health.CurrentValue;
                    GameContext.Current.CivilizationManagers[Fleet.OwnerID].SitRepEntries
                        .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                    //Console.WriteLine(_text);

                    _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > We got medical supply from * "
                        + Fleet.Name + " * ( " + Fleet.Owner.ShortName
                        + " Medical Ship ): health before: " + oldHealth + " > new: "
                        + Fleet.Sector.System.Colony.Health.CurrentValue;
                    GameContext.Current.CivilizationManagers[Fleet.Sector.System.OwnerID].SitRepEntries
                        .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                    //Console.WriteLine(_text);
                }

                //for actual help > double values
                _delta_trust *= 2;
                _delta_regard *= 2;

            Skip_Help:;
                //If the colony is not ours, just doing small medical help + increase regard + trust etc
                if (Fleet.Sector.System.Colony is null) // currentx
                {
                    _text = "do nothing";
                }
                else if (Fleet.Sector.System.Owner != null
                    && Fleet.Sector.System.Colony.Owner != null
                    && Fleet.Sector.System.Owner != Fleet.Owner)
                {
                    ForeignPower foreignPower = Diplomat.Get(Fleet.Sector.System.Owner).GetForeignPower(Fleet.Owner);
                    // healt was already Adjusted above
                    //healthAdjustment = ((healthAdjustment - 1) / 3) + 1;

                    // only small medical help = +1
                    //_ = Fleet.Sector.System.Colony.Health.AdjustCurrent(healthAdjustment);  // 10%
                    //Fleet.Sector.System.Colony.Health.UpdateAndReset();
                    //ToDo: SitRep

                    // send a medical ship to other civilization's colony and get trust
                    if (Fleet.Sector.System.Colony.Owner != Fleet.Owner
                        && Fleet.Ships.Any(s => s.ShipType == ShipType.Medical))
                    {
                        DiplomacyHelper.Apply_TrustChange("Medical help by fleet", _delta_trust, Fleet.Sector.System.Owner, Fleet.Owner);
                        DiplomacyHelper.ApplyRegardChange("Medical help by fleet", _delta_regard, Fleet.Sector.System.Owner, Fleet.Owner);
                        Diplomat.Get(Fleet.Owner).GetForeignPower(Fleet.Sector.System.Owner).UpdateRegardAndTrustMeters();

                        _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > * " + Fleet.Name
                            + " * (our Medical Ship) provided help and increased: TRUST +" + _delta_trust
                            + ", REGARD +" + _delta_regard
                            ;
                        GameContext.Current.CivilizationManagers[Fleet.OwnerID].SitRepEntries
                            .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                        //Console.WriteLine(_text);

                        _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > We got medical supply from * "
                            + Fleet.Name + " * ( " + Fleet.Owner.ShortName
                            + " Medical Ship ): this increased: TRUST +" + _delta_trust
                            + ", REGARD +" + _delta_regard
                            ;
                        GameContext.Current.CivilizationManagers[Fleet.Sector.System.OwnerID].SitRepEntries
                            .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                        //Console.WriteLine(_text);
                    }
                    // Nonaggression treaty - you promissed not to go into the other empires space - go there and trust is lost, aggrement canceled
                    else if (GameContext.Current.AgreementMatrix
                        .IsAgreementActive(Fleet.Owner, Fleet.Sector.System.Colony.Owner, ClauseType.TreatyNonAggression))
                    {
                        DiplomacyHelper.Apply_TrustChange("Fleet provided NO medical help", _delta_trust * -1, Fleet.Sector.System.Owner, Fleet.Owner);
                        DiplomacyHelper.ApplyRegardChange("Fleet provided NO medical help", _delta_regard * -1, Fleet.Sector.System.Owner, Fleet.Owner);
                        Diplomat.Get(Fleet.Owner).GetForeignPower(Fleet.Sector.System.Owner).UpdateRegardAndTrustMeters();
                        // foreignPower.CancelTreaty();  // no cancel, just decrease regard+trust

                        _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > * " + Fleet.Name
                            + " * (our Medical Ship) provided NO help. This decreased: TRUST -" + _delta_trust * -1
                            + ", REGARD +" + _delta_regard * -1
                            ;
                        GameContext.Current.CivilizationManagers[Fleet.OwnerID].SitRepEntries
                            .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                        Console.WriteLine(_text);

                        _text = Fleet.Location + " " + Fleet.Sector.System.Name + " > We got NO medical supply from * "
                            + Fleet.Name + " * ( " + Fleet.Owner.ShortName
                            + " Medical Ship ): This decreased: TRUST -" + _delta_trust * -1
                            + ", REGARD +" + _delta_regard * -1
                            ;
                        GameContext.Current.CivilizationManagers[Fleet.Sector.System.OwnerID].SitRepEntries
                            .Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.Gray));
                        Console.WriteLine(_text);


                        //firstManager.SitRepEntries.Add(new WarDeclaredSitRepEntry(secondCiv, firstCiv));
                        //secondManager.SitRepEntries.Add(new WarDeclaredSitRepEntry(secondCiv, firstCiv));
                        ////var soundPlayer = new SoundPlayer("Resources/SoundFX/GroundCombat/Bombardment_SM.ogg"); ToDo - not working yet
                    }

                    _text = Fleet.ObjectID
                        + " " + Fleet.Name + " at "
                        + " " + Fleet.Sector.System.Colony.Name
                        //+ " " + Fleet.Sector.System.Colony.ObjectID 
                        + " " + Fleet.Sector.System.Colony.Location + ": REGARD + TRUST adjusted = "
                        ;

                    //Console.WriteLine(_text);
                    //GameLog.Core.ColoniesDetails.DebugFormat(_text);
                }
            }
        }

        public override bool IsComplete
        {
            get
            {
                if (Fleet is null)
                {
                    return true;
                }
                else
                {
                    Fleet.Order = FleetOrders_All.IdleOrder;
                    return Fleet.Sector.System.Colony.Health.CurrentValue > 94;
                }
            }
        }
    }
    #endregion

    #region SpyOnOrder

    [Serializable]
    public sealed class SpyOnOrder : FleetOrder
    {
        private readonly bool _isComplete;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_SPY_ON");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_SPY_ON");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_SPY_ON"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override FleetOrder Create()
        {
            return new SpyOnOrder();
        }

        public override bool IsComplete => _isComplete;

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public SpyOnOrder()
        {
            _isComplete = false;
        }

        private Ship FindBestSpyOnShip()
        {
            Ship bestShip = null;
            foreach (Ship ship in Fleet.Ships)
            {
                if (ship.ShipType == ShipType.Spy)
                {
                    if ((bestShip == null)
                        || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
                    {
                        bestShip = ship;
                    }
                }
            }
            return bestShip;
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            //var _civM = GameContext.Current.CivilizationManagers[fleet.Owner];
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }
            // if (_civM.SpiedCivList.Where(S => S.CivID == fleet.Sector.System.Colony.OwnerID).Any()) // only install spy network once per empire
            // return false;
            if (fleet.Sector.System == null)
            {
                return false;
            }

            if (fleet.Sector.System.Colony == null)
            {
                return false;
            }

            if (fleet.Sector.IsOwned && (fleet.Sector.Owner == fleet.Owner))
            {
                return false;
            }

            if (fleet.Sector.Owner.CivID == 6) // borg systems us sabotage order
            {
                return false;
            }

            if (!fleet.Sector.Owner.IsEmpire)  // if it is NOT an empire, return false
            {
                return false;
            }

            // 2025-01-05
            //if (fleet.Sector.System.Colony.Name != fleet.Sector.Owner.HomeSystemName)
            //{
            //    return false;
            //}

            foreach (Ship ship in fleet.Ships)
            {
                if (ship.ShipType == ShipType.Spy)
                {
                    return true;
                }

            }
            return false;
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();
            if (!IsAssigned)
            {
                return;
            }

            if (_isComplete)
            {
                return;
            }

            Ship spyOnShip = FindBestSpyOnShip();
            if (spyOnShip == null)
            {
                return;
            }

            CreateSpyOn(
                Fleet.Owner,
                Fleet.Sector.System);
            //GameContext.Current.Universe.Destroy(SpyOnShip);
        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (!Fleet.Route.IsEmpty)
            {
                Fleet.Route = TravelRoute.Empty;
            }
        }

        private static void CreateSpyOn(Civilization _civ, StarSystem _system)
        {
            UniverseObjectList<Colony> _colonies = GameContext.Current.CivilizationManagers[_system.Owner].Colonies;
            GameEngine.Get_civM(_civ, out CivilizationManager _civM);
            string _text = "";
            //IntelHelper.NewSpiedColonies; ???????
            //var _civM = GameContext.Current.CivilizationManagers[_civ];

            //int defenseIntelligence = GameContext.Current.CivilizationManagers[_system.Owner].TotalIntelligence + 1;  // TotalIntelligence of attacked _civ
            //if (defenseIntelligence - 1 < 0.1)
            //    defenseIntelligence = 2;

            //int attackingIntelligence = GameContext.Current.CivilizationManagers[_civ].TotalIntelligence + 1;  // TotalIntelligence of attacked _civ
            //if (attackingIntelligence - 1 < 0.1)
            //    attackingIntelligence = 1;

            //int ratio = attackingIntelligence / defenseIntelligence;
            ////max ratio for no exceeding gaining points
            //if (ratio > 10)
            //    ratio = 10;

            IntelHelper.SendXSpiedY(_civ, _system.Owner, _colonies);
            _text = "Step_5632:; SpyON: by " + _civ + " against " + _system.Owner + ": " + _colonies.Count + " _colonies";
            Console.WriteLine(_text);
            _civM.SitRepEntries.Add(new ReportEntry_CoS(_civ, _system.Location, _text, "", "", SitRepPriority.RedYellow));
            //GameLog.Client.Test.DebugFormat(_text);
        }
    }

    #endregion

    //#region RaidOrder

    //[Serializable]
    //public sealed class RaidOrder : FleetOrder
    //{
    //    private readonly bool _isComplete;

    //    public override string OrderName
    //    {
    //        get { return ResourceManager.GetString("FLEET_ORDER_RAID"); }
    //    }

    //    public override string Status
    //    {
    //        get { return ResourceManager.GetString("FLEET_ORDER_RAID"); }
    //    }

    //    public override FleetOrder Create()
    //    {
    //        return new RaidOrder();
    //    }

    //    public override bool IsComplete
    //    {
    //        get { return _isComplete; }
    //    }

    //    public override bool IsCancelledOnRouteChange
    //    {
    //        get { return true; }
    //    }

    //    public override bool IsRouteCancelledOnAssign
    //    {
    //        get { return true; }
    //    }

    //    public override bool WillEngageHostiles
    //    {
    //        get { return false; }
    //    }

    //    public RaidOrder()
    //    {
    //        _isComplete = false;
    //    }

    //    private Ship FindBestRaidShip()
    //    {
    //        Ship bestShip = null;
    //        foreach (Ship ship in Fleet.Ships)
    //        {
    //            if (ship.ShipType == ShipType.FastAttack)
    //            {
    //                if ((bestShip == null)
    //                    || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
    //                {
    //                    bestShip = ship;
    //                }
    //            }
    //        }
    //        return bestShip;
    //    }

    //    public override bool IsValidOrder(Fleet fleet)
    //    {
    //        return false; // replaced by AssetsScreen spy missions
    //        //if (!base.IsValidOrder(fleet))
    //        //    return false;
    //        //if (fleet.Sector.System == null)
    //        //    return false;
    //        //if (!fleet.Sector.System.HasColony)
    //        //    return false;
    //        //if (fleet.Sector.System.Owner == fleet.Owner)
    //        //    return false;
    //        //if (!fleet.Ships.Any(s => s.ShipType == ShipType.FastAttack))
    //        //    return false;

    //        //return true;
    //    }

    //    protected internal override void OnTurnBeginning()
    //    {
    //        base.OnTurnBeginning();
    //        if (_isComplete)
    //            return;
    //        var raidShip = FindBestRaidShip();
    //        if (raidShip == null)
    //            return;

    //        var raidedCiv = GameContext.Current.CivilizationManagers[Fleet.Sector.System.Owner];
    //        var raiderCiv = GameContext.Current.CivilizationManagers[Fleet.Owner];

    //        int defenseIntelligence = raidedCiv.TotalIntelligenceProduction + 1;
    //        if (defenseIntelligence - 1 < 0.1)
    //            defenseIntelligence = 2;

    //        int attackingIntelligence = raiderCiv.TotalIntelligenceProduction + 1;
    //        if (attackingIntelligence - 1 < 0.1)
    //            attackingIntelligence = 1;

    //        int ratio = attackingIntelligence / defenseIntelligence;
    //        if (ratio > 10)
    //            ratio = 10;

    //        //TODO: Actually do something with the ratio

    //        GameLog.Core.Intel.DebugFormat("{0} is raiding {1} at {2} (AttackIntel={3}, DefenseIntel={4}, Ratio={5})",
    //            raiderCiv, raidedCiv, Fleet.Sector.System, attackingIntelligence, defenseIntelligence, ratio);

    //        int gainedCredits = Fleet.Sector.System.Colony.TaxCredits;

    //        if (gainedCredits > 10)
    //            gainedCredits = gainedCredits * ratio / 10;

    //        GameLog.Core.Intel.DebugFormat("{0} gained {1} by raiding the {2} colony at {3}",
    //            raiderCiv, gainedCredits, raidedCiv, Fleet.Sector.System);
    //        GameLog.Core.Intel.DebugFormat("{0} credits - Before={1}, After={2}",
    //            raiderCiv.Credits.CurrentValue, raiderCiv.Credits.CurrentValue + gainedCredits);
    //        GameLog.Core.Intel.DebugFormat("{0} credits - Before={1}, After={2}",
    //            raidedCiv.Credits.CurrentValue, raidedCiv.Credits.CurrentValue - gainedCredits);

    //        raiderCiv.SitRepEntries.Add(new NewRaidSitRepEntry(raidedCiv.Civilization, Fleet.Sector.System.Colony, gainedCredits, raidedCiv.Credits.CurrentValue));

    //        raiderCiv.Credits.AdjustCurrent(gainedCredits);
    //        raidedCiv.Credits.AdjustCurrent(gainedCredits * -1);
    //    }

    //    protected internal override void OnOrderAssigned()
    //    {
    //        base.OnOrderAssigned();
    //        if (!Fleet.Route.IsEmpty)
    //            Fleet.Route = TravelRoute.Empty;
    //    }
    //}
    //#endregion

    #region SabotageOrder

    [Serializable]
    public sealed class SabotageOrder : FleetOrder
    {
        private readonly bool _isComplete;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_SABOTAGE");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_SABOTAGE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_SABOTAGE"), Status)
        //+ FleetOrder.StatusAddon();
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override FleetOrder Create()
        {
            return new SabotageOrder();
        }

        public override bool IsComplete => _isComplete;

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public SabotageOrder()
        {
            _isComplete = false;
        }

        private Ship FindBestSabotageShip()
        {
            Ship bestShip = null;
            foreach (Ship ship in Fleet.Ships)
            {
                if (ship.ShipType == ShipType.Spy)
                {
                    if ((bestShip == null)
                        || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
                    {
                        bestShip = ship;
                    }
                }
            }
            return bestShip;
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            // Borg systems only in place of AssetsScreen spy missions for the rest
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (fleet.Sector.System == null)
            {
                return false;
            }
            //try // no owner for wormholes....
            //{
            //    if (fleet.Sector.Owner.Key == "BORG" || fleet.Sector.Owner.Key == null)
            //        return false;
            //}
            //catch { }
            //if (fleet.Sector.IsOwned && (fleet.Sector.Owner == fleet.Owner))
            //    return false;
            try
            {
                if (fleet.Sector.Owner != null && fleet.Sector.Owner.Key == "BORG")
                {
                    foreach (Ship ship in fleet.Ships)
                    {
                        if (ship.ShipType == ShipType.Spy)
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();
            if (_isComplete)
            {
                return;
            }

            Ship sabotageShip = FindBestSabotageShip();
            if (sabotageShip == null)
            {
                return;
            }

            CreateSabotage(
                Fleet.Owner,
                Fleet.Sector.System);
            _ = GameContext.Current.Universe.Destroy(sabotageShip);
        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (!Fleet.Route.IsEmpty)
            {
                Fleet.Route = TravelRoute.Empty;
            }
        }

        private static void CreateSabotage(Civilization civ, StarSystem system)
        {
            //var sabotagedCiv = GameContext.Current.CivilizationManagers[_system.Owner].Colonies;
            CivilizationManager _civM = GameContext.Current.CivilizationManagers[civ.Key];
            int ratioLevel = 1;

            int defenseIntelligence = GameContext.Current.CivilizationManagers[system.Owner].TotalIntelligenceProduction + 1;  // TotalIntelligence of attacked _civ
            if (defenseIntelligence - 1 < 0.1)
            {
                defenseIntelligence = 2;
            }

            int attackingIntelligence = GameContext.Current.CivilizationManagers[civ].TotalIntelligenceProduction + 1;  // TotalIntelligence of attacked _civ
            if (attackingIntelligence - 1 < 0.1)
            {
                attackingIntelligence = 1;
            }

            int ratio = attackingIntelligence / defenseIntelligence;
            //max ratio for no exceeding gaining points
            if (ratio > 10)
            {
                ratio = 10;
            }

            GameLog.Core.Intel.DebugFormat("owner= {0}, _system= {1} is SABOTAGED by _civ= {2} (Intelligence: defense={3}, attack={4}, ratio={5})",
                system.Owner, system.Name, civ.Name, defenseIntelligence, attackingIntelligence, ratio);

            GameLog.Core.Intel.DebugFormat("Owner= {0}, _system= {1} at {2} (sabotaged): Energy={3} out of facilities={4}, in total={5}",
                system.Owner, system.Name, system.Location,
                system.Colony.GetEnergyUsage(),
                system.Colony.GetActiveFacilities(ProductionCategory.Energy),
                system.Colony.GetTotalFacilities(ProductionCategory.Energy));
            GameLog.Core.Intel.DebugFormat("{0}: Facilities_Total3_Energy before={1}",
                system.Name, system.Colony.GetTotalFacilities(ProductionCategory.Energy));

            //Effect of sabatoge
            int removeEnergyFacilities = 0;
            if (system.Colony.GetTotalFacilities(ProductionCategory.Energy) > 1 && ratio > 1)// Energy: remaining everything down to 1, for ratio: first value > 1 is 2, so ratio must be 2 or more
            {
                removeEnergyFacilities = 1;
                system.Colony.RemoveFacilities(ProductionCategory.Energy, 1);
                ratioLevel = 1;
            }

            // if ratio > 2 than remove one more  EnergyFacility
            if (system.Colony.GetTotalFacilities(ProductionCategory.Energy) > 2 && ratio > 2)// Energy: remaining everything down to 1, for ratio: first value > 1 is 2, so ratio must be 2 or more
            {
                removeEnergyFacilities = 3;  //  2 and one from before
                system.Colony.RemoveFacilities(ProductionCategory.Energy, 2);
                ratioLevel = 2;
            }

            // if ratio > 3 than remove one more  EnergyFacility
            if (system.Colony.GetTotalFacilities(ProductionCategory.Energy) > 3 && ratio > 3)// Energy: remaining everything down to 1, for ratio: first value > 1 is 2, so ratio must be 2 or more
            {
                removeEnergyFacilities = 5;  //   3 and 3 from before = 6 in total , max 6 should be enough for one sabotage ship
                system.Colony.RemoveFacilities(ProductionCategory.Energy, 3);
                ratioLevel = 3;
            }

            if (system.Colony.GetTotalFacilities(ProductionCategory.Energy) > 0)
            {
                CivilizationManager attacked_civM = GameContext.Current.CivilizationManagers[system.Owner];
                attacked_civM.SitRepEntries.Add(new NewSabotagedSitRepEntry(
                       system.Owner, civ, system.Colony, ProductionCategory.Energy.ToString(), removeEnergyFacilities, system.Colony.GetTotalFacilities(ProductionCategory.Energy), civ.ShortName, ratioLevel));

                _civM.SitRepEntries.Add(new NewSabotagingSitRepEntry(
                        civ, system.Owner, system.Colony, ProductionCategory.Energy.ToString(), removeEnergyFacilities, system.Colony.GetTotalFacilities(ProductionCategory.Energy), civ.ShortName, ratioLevel));
            }
            //GameLog.Core.Intel.DebugFormat("{0}: Facilities_Total3_Energy after={1}", _system.Name, _system.Colony.GetTotalFacilities(ProductionCategory.Energy));
            //_civM.SitRepEntries.Add(new NewSabotageFromShipSitRepEntry(_civ, _system.Colony, removeEnergyFacilities, _system.Colony.GetTotalFacilities(ProductionCategory.Energy)));

        }
    }

    #endregion

    #region ScrapShip // 2023-07-29

    [Serializable]
    // Diplomatic mission ... by sending a diplomatic ship, treaties are easier to make in DiplomaticScreen
    // positive: ...increasing Regard + Trust
    // negative: ...exit membership from foreign empire
    // positive to your systems, _colonies: increasing morale earth first
    public sealed class ScrapShipOrder : FleetOrder
    {
        private readonly bool _isComplete;
        private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_SCRAP_SHIP");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_SCRAP_SHIP");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_SCRAP_SHIP"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override FleetOrder Create()
        {
            return new ScrapShipOrder();
        }

        public override bool IsComplete => _isComplete;

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public ScrapShipOrder()
        {
            _isComplete = false;
        }

        //private Ship FindBestScrapShipShip()
        //{
        //    Ship bestShip = null;
        //    foreach (Ship ship in Fleet.Ships)
        //    {
        //        if (ship.ShipType == ShipType.Diplomatic)
        //        {
        //            if ((bestShip == null)
        //                || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
        //            {
        //                bestShip = ship;
        //            }
        //        }
        //    }
        //    return bestShip;
        //}

        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (fleet.Sector.System == null)
            {
                return false;
            }

            //if (fleet.Sector.System.Name != fleet.Owner.HomeSystemName)
            //{
            //    return false;
            //}

            //if (!fleet.Sector.System.HasColony)
            //{
            //    return false;
            //}

            //if (!fleet.Ships.Any(s => s.ShipType == ShipType.Diplomatic))
            //{
            //    return false;
            //}

            //if (fleet.Sector.System.Owner.Key == "BORG")
            //{
            //    return false;
            //}

            return true;
        }

        protected internal override void OnTurnBeginning()
        {
            CivilizationManager _civM = GameContext.Current.CivilizationManagers[Fleet.Owner];
            base.OnTurnBeginning();
            if (_isComplete)
            {
                return;
            }
            _text = Fleet.Location
                + " > " + Fleet.ObjectID
                + ": * " + Fleet.Name
                + " * ( " + Fleet.ClassName
                + " ) > " + ResourceManager.GetString("SCRAPPED")
                ;

            _civM.SitRepEntries.Add(new ReportEntry_CoS(
                    Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.RedYellow));

            Fleet.Destroy(); // Order was SCRAPPED

        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (!Fleet.Route.IsEmpty)
            {
                Fleet.Route = TravelRoute.Empty;
            }
        }

    }

    #endregion ScrapShip

    #region InfluenceOrder

    [Serializable]
    // Diplomatic mission ... by sending a diplomatic ship, treaties are easier to make in DiplomaticScreen
    // positive: ...increasing Regard + Trust
    // negative: ...exit membership from foreign empire
    // positive to your systems, _colonies: increasing morale earth first
    public sealed class InfluenceOrder : FleetOrder
    {
        private readonly bool _isComplete;
        //private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_INFLUENCE");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_INFLUENCE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_INFLUENCE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override FleetOrder Create()
        {
            return new InfluenceOrder();
        }

        public override bool IsComplete => _isComplete;

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public InfluenceOrder()
        {
            _isComplete = false;
        }

        private Ship FindBestInfluenceShip()
        {
            Ship bestShip = null;
            foreach (Ship ship in Fleet.Ships)
            {
                if (ship.ShipType == ShipType.Diplomatic)
                {
                    if ((bestShip == null)
                        || (ship.ShipDesign.WorkCapacity > bestShip.ShipDesign.WorkCapacity))
                    {
                        bestShip = ship;
                    }
                }
            }
            return bestShip;
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (fleet.Sector.System == null)
            {
                return false;
            }

            if (!fleet.Sector.System.HasColony)
            {
                return false;
            }

            if (!fleet.Ships.Any(s => s.ShipType == ShipType.Diplomatic))
            {
                return false;
            }

            if (fleet.Sector.System.Owner.Key == "BORG")
            {
                return false;
            }

            return true;
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();
            if (_isComplete)
            {
                return;
            }
            string _text = "";

            Ship _influenceShip = FindBestInfluenceShip();
            if (_influenceShip == null)
            {
                return;
            }

            CivilizationManager influencedCiv = GameContext.Current.CivilizationManagers[Fleet.Sector.System.Owner];
            CivilizationManager influencerCiv = GameContext.Current.CivilizationManagers[Fleet.Owner];

            // plan is: 
            // - maxValue for Trust = 1000 .... increasing a little bit quicker than Regard
            // - maxValue for Regard= 1000 .... from Regard treaties are affected (see \Resources\Data\DiplomacyTables.txt Line 1 RegardLevels

            UnitAI.CreateUpdateFleetText(Fleet, out string _fleetText);

            // part 1: increase morale at own colony  // not above 95 so it's just for bad morale (population in bad mood)
            if (Fleet.Sector.System.Owner == Fleet.Owner)
            {
                _text = GameEngine.LocationString(Fleet.Location.ToString())
                     + _fleetText
                     + " is influencing the colony"
                     ;
                Console.WriteLine("Step_5432:; " + _text);
                //GameLog.Core.Diplomacy.DebugFormat(_text);
                if (Fleet.Sector.System.Colony.Morale.CurrentValue < 95)
                {
                    _ = Fleet.Sector.System.Colony.Morale.AdjustCurrent(+3);
                    Fleet.Sector.System.Colony.Morale.UpdateAndReset();

                    _text = GameEngine.LocationString(Fleet.Location.ToString())
                         + _fleetText
                         + " successfully increased the morale"
                         ;
                    Console.WriteLine("Step_5434:; " + _text);
                    //GameLog.Core.Diplomacy.DebugFormat(_text);
                    //GameLog.Core.Diplomacy.DebugFormat("{0} successfully increased the morale at {1}",
                    //    influencerCiv, Fleet.Sector.System.Name);
                }
                return;
            }
            // part 2: to AI race
            if (!Fleet.Sector.System.Owner.IsHuman)
            {
                Diplomat diplomat = Diplomat.Get(Fleet.Sector.System.Owner);
                ForeignPower foreignPower = diplomat.GetForeignPower(Fleet.Owner);
                DiplomacyHelper.ApplyRegardChange("_system influenced", +25, influencerCiv.Civilization, influencedCiv.Civilization);
                //foreignPower.AddRegardEvent(new RegardEvent(30, RegardEventType.DiplomaticShip, +50));
                DiplomacyHelper.Apply_TrustChange("_system influenced", +20, influencerCiv.Civilization, influencedCiv.Civilization);

                _text = _fleetText + " > "
                         + influencerCiv.Civilization + " is attempting to influence the "
                         + influencedCiv.Civilization
                         + ", regard = " + foreignPower.DiplomacyData.Regard.CurrentValue
                         + ", trust = " + foreignPower.DiplomacyData.Trust.CurrentValue
                         ;
                Console.WriteLine("Step_5438:; " + _text);

                //GameLog.Core.Diplomacy.DebugFormat("{0} is attempting to influence the {1} at {2} regard ={3} trust ={4}",
                //       influencerCiv, influencedCiv, Fleet.Sector.System,
                //       foreignPower.DiplomacyData.Regard.CurrentValue, foreignPower.DiplomacyData.Trust.CurrentValue);
            }
        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (!Fleet.Route.IsEmpty)
            {
                Fleet.Route = TravelRoute.Empty;
            }
        }

    }

    #endregion

    #region TowOrder

    [Serializable]
    public sealed class TowOrder : FleetOrder
    {
        private int _targetFleetId = -1;
        private bool _shipsLocked;
        private bool _orderLocked;
        private FleetOrder _lastOrder;

        public override object Target
        {
            get => TargetFleet;
            set
            {
                if (value == null)
                {
                    TargetFleet = null;
                }

                TargetFleet = value is Fleet ? value as Fleet : throw new ArgumentException("Target must be of type Supremacy.Orbitals.Fleet");

                OnPropertyChanged("Target");
            }
        }

        public Fleet TargetFleet
        {
            get => GameContext.Current.Universe.Objects[_targetFleetId] as Fleet;
            private set
            {
                Fleet currentTarget = TargetFleet;
                if (currentTarget != null)
                {
                    EndTow();
                }

                _targetFleetId = value == null ? -1 : value.ObjectID;

                OnPropertyChanged("TargetFleet");
            }
        }

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_TOW");

        public override string Status => string.Format(
                    ResourceManager.GetString("FLEET_ORDER_STATUS_TOW"),
                    TargetFleet);

        public new string TaskForceStatusText => GetTaskForceStatusText();
        //public override string TaskForceStatusText // (Fleet fleet) > status or eta x Turns (to go) 
        //{
        //    get
        //    {
        //        if (Fleet != null && !Fleet.Route.IsEmpty)
        //        {
        //            int turns = Fleet.Route.Length / Fleet.Speed;
        //            string formatString;
        //            if ((Fleet.Route.Length % Fleet.Speed) != 0)
        //            {
        //                turns++;
        //            }

        //            formatString = turns == 1 ? ResourceManager.GetString("ORDER_ETA_TURN_MULTILINE") : ResourceManager.GetString("ORDER_ETA_TURNS_MULTILINE");

        //            return string.Format(formatString, Status, turns);
        //        }
        //        return Status;
        //    }
        //}

        public override bool WillEngageHostiles => false;

        public override bool IsComplete
        {
            get
            {
                Fleet targetFleet = TargetFleet;
                return (targetFleet != null) && targetFleet.IsInTow && !targetFleet.IsStranded && Fleet.Route.IsEmpty;
            }
        }

        public override FleetOrder Create()
        {
            return new TowOrder();
        }

        public override bool IsTargetRequired(Fleet fleet)
        {
            return true;
        }

        private void BeginTow()
        {
            if (TargetFleet.IsInTow)
            {
                return;
            }

            TargetFleet.IsInTow = true;

            if (!TargetFleet.Order.IsCancelledOnRouteChange)
            {
                _lastOrder = TargetFleet.Order;
                _orderLocked = TargetFleet.IsOrderLocked;
            }

            _shipsLocked = TargetFleet.AreShipsLocked;

            TargetFleet.LockShips();

            if (_orderLocked)
            {
                TargetFleet.UnlockOrder();
            }

            TargetFleet.SetOrder(FleetOrders_All.MissionOrder.Create());
            TargetFleet.LockOrder();

            if (TargetFleet.IsRouteLocked)
            {
                TargetFleet.UnlockRoute();
            }

            TargetFleet.SetRoute(TravelRoute.Empty);
            TargetFleet.LockRoute();

            Fleet.LockShips();
        }

        private void EndTow()
        {
            if (!TargetFleet.IsInTow)
            {
                return;
            }

            TargetFleet.UnlockOrder();
            TargetFleet.UnlockRoute();

            if (_lastOrder != null)
            {
                TargetFleet.SetOrder(_lastOrder);
            }
            else
            {
                TargetFleet.SetOrder(TargetFleet.GetDefaultOrder());
            }

            if (_orderLocked)
            {
                TargetFleet.LockOrder();
            }

            if (!_shipsLocked)
            {
                TargetFleet.UnlockShips();
            }

            TargetFleet.IsInTow = false;

            Fleet.UnlockShips();
        }

        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (TargetFleet != null)
            {
                BeginTow();
            }
        }

        protected internal override void OnOrderCancelled()
        {
            if (TargetFleet != null)
            {
                EndTow();
            }

            base.OnOrderCancelled();
        }

        protected internal override void OnOrderCompleted()
        {
            if (TargetFleet != null)
            {
                EndTow();
            }

            base.OnOrderCompleted();
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();

            Fleet targetFleet = TargetFleet;
            if ((targetFleet != null) && targetFleet.IsInTow)
            {
                TargetFleet.SetRoute(TravelRoute.Empty);
            }
        }

        protected internal override void OnTurnEnding()  // TowOrder
        {
            base.OnTurnEnding();

            Fleet targetFleet = TargetFleet;
            CivilizationManager _civM = GameContext.Current.CivilizationManagers[Fleet.OwnerID];

            if (targetFleet != null)
            {
                Ship ship = targetFleet.Ships.SingleOrDefault();
                if ((ship != null) && (!FleetHelper.IsFleetInFuelRange(targetFleet)))
                {
                    int fuelNeeded = ship.FuelReserve.Maximum - ship.FuelReserve.CurrentValue;
                    _ = ship.FuelReserve.AdjustCurrent(_civM.Resources[ResourceType.Deuterium].AdjustCurrent(-fuelNeeded));
                }
            }

            if (IsComplete)
            {
                Fleet.SetOrder(Fleet.GetDefaultOrder());
            }
        }

        public override void OnFleetMoved()
        {
            base.OnFleetMoved();
            if (TargetFleet != null)
            {
                TargetFleet.Location = Fleet.Location;
            }
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (fleet.Ships.Count != 1)
            {
                return false;
            }

            if (fleet == Fleet && fleet.IsStranded)
            {
                return false;
            }

            return true;
        }

        public override IEnumerable<object> FindTargets(Fleet source)
        {
            List<object> targets = new List<object>();
            foreach (Fleet targetFleet in GameContext.Current.Universe.FindAt<Fleet>(source.Location))
            {
                if ((targetFleet != source)
                    && (targetFleet.Owner == source.Owner)
                    && (targetFleet.Ships.Count == 1)
                    && targetFleet.IsStranded)
                {
                    targets.Add(targetFleet);
                }
            }
            return targets;
        }
    }

    #endregion

    #region Wormhole Order


    [Serializable]
    public sealed class WormholeOrder : FleetOrder
    {
        private MapLocation _startingLocation;
        //private string _text;

        //[NonSerialized]
        //private string _text;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_ENTER_WORMHOLE");
        public override string Status => string.Format(ResourceManager.GetString("FLEET_ORDER_ENTER_WORMHOLE"), Fleet);
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("ORDER_ENTER_WORMHOLE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;
        public override bool IsComplete => Fleet.Location != _startingLocation;
        public override FleetOrder Create() { return new WormholeOrder(); }
        public override bool IsTargetRequired(Fleet fleet) { return false; }
        protected internal override void OnOrderAssigned()
        {
            base.OnOrderAssigned();
            if (Fleet != null)
            {
                _startingLocation = Fleet.Location;
            }
        }

        protected internal override void OnTurnEnding()  // WormholeOrder
        {

            if (Fleet != null)
            {
                CivilizationManager _civM = GameContext.Current.CivilizationManagers[Fleet.OwnerID];
                string _text = "";
                //Wormhole leads nowhere so destroy the fleet
                if (Fleet.Sector.System.WormholeDestination == null)
                {
                    _text = Fleet.Location
                        + " > " + Fleet.ObjectID
                        + " > " + Fleet.Name
                        + " > " + Fleet.ClassName
                        + " > " + ResourceManager.GetString("DESTROYED_BY_WORMHOLE")

                        ;
                    Console.WriteLine(_text);
                    _civM.SitRepEntries.Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.RedYellow));
                    //GameLog.Core.General.DebugFormat("Fleet {0} destroyed by wormhole at {1}", Fleet.ObjectID, Fleet.Location);
                    //_civM.SitRepEntries.Add(new ShipDestroyedInWormholeSitRepEntry(Fleet.Owner, Fleet.Location));


                    Fleet.Destroy(); // unstable wormhole leads nowhere, so destroy the fleet
                }
                else
                {
                    Fleet.Location = (MapLocation)Fleet.Sector.System.WormholeDestination;

                    _text = Fleet.Location
                        + " > " + Fleet.ObjectID
                        + " > " + Fleet.Name
                        + " > " + Fleet.ClassName
                        + " > " + ResourceManager.GetString("MOVED_BY_WORMHOLE")
                        //+ " > " + ResourceManager.GetString("MOVED_BY_WORMHOLE")

                        ;
                    Console.WriteLine(_text);
                    _civM.SitRepEntries.Add(new ReportEntry_CoS(Fleet.Owner, Fleet.Location, _text, "", "", SitRepPriority.RedYellow));
                    //GameLog.Core.General.DebugFormat("Fleet {0} entered wormhole at {1} and was moved to {2}", Fleet.ObjectID, _startingLocation, Fleet.Location);

                    if (IsComplete) { Fleet.SetOrder(Fleet.GetDefaultOrder()); }
                }
            }
        }

        public override bool IsValidOrder(Fleet fleet)
        {

            if (fleet.Sector.System != null && fleet.Sector.System.StarType == StarType.Wormhole)
            {
                return true;
            }

            return false;
        }

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;
    }
    #endregion

    #region Collect Deuterium Order

    [Serializable]
    public sealed class CollectDeuteriumOrder : FleetOrder
    {
        private int _turnsCollecting;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_COLLECT_DEUTERIUM");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_COLLECT_DEUTERIUM");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_COLLECT_DEUTERIUM"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool WillEngageHostiles => false;

        public override FleetOrder Create()
        {
            return new CollectDeuteriumOrder();
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            if (!base.IsValidOrder(fleet))
            {
                return false;
            }

            if (!FleetHelper.IsFleetInFuelRange(fleet))
            {
                bool needsFuel = false;
                foreach (Ship ship in fleet.Ships)
                {
                    if (ship.FuelReserve.IsMaximized)
                    {
                        continue;
                    }

                    needsFuel = true;
                    break;
                }
                if (needsFuel)
                {
                    StarSystem system = fleet.Sector.System;
                    if (system != null)
                    {
                        return (system.StarType == StarType.Nebula) || system.ContainsPlanetType(PlanetType.GasGiant);
                    }
                }
            }
            return false;
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();

            if ((++_turnsCollecting % 2) != 0)
            {
                return;
            }

            foreach (Ship ship in Fleet.Ships)
            {
                _ = ship.FuelReserve.AdjustCurrent(1);
            }
        }
    }

    #endregion

    #region Build Station Order

    [Serializable]
    public sealed class BuildStationOrder : FleetOrder
    {
        private bool _finished;
        private StationBuildProject _buildProject;
        private string _stationDesignName;

        //[NonSerialized]
        //private string _text;
        //private int turnnumber = GameContext.Current.TurnNumber;

        public StationDesign StationDesign => BuildProject.BuildDesign as StationDesign;

        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_BUILD_STATION");

        public override string Status
        {
            get
            {
                if (_buildProject != null)
                    _stationDesignName = _buildProject.StationDesign.Name;
                else
                    _stationDesignName = ResourceManager.GetString("FLEET_ORDER_STATUS_BUILD_UNKNOWN_STATION");

                return string.Format(
                    ResourceManager.GetString("FLEET_ORDER_STATUS_BUILD_STATION"),
                    _stationDesignName);
            }
        }

        // 2026-11-29 > out, to get the virtual one with % built

        public new string TaskForceStatusText => GetTaskForceStatusText();



        //public override new new new string TaskForceStatusText // unknown or FLEET_ORDER_STATUS_BUILD_STATION
        //{
        //    get
        //    {
        //        if (_buildProject != null)
        //            _stationDesignName = _buildProject.StationDesign.Name;
        //        else
        //            _stationDesignName = ResourceManager.GetString("FLEET_ORDER_STATUS_BUILD_UNKNOWN_STATION");

        //        return string.Format(
        //            ResourceManager.GetString("FLEET_ORDER_STATUS_BUILD_STATION"),
        //            _stationDesignName);
        //    }
        //}


        public override string TargetDisplayMember => "BuildDesign.LocalizedName";

        public override object Target
        {
            get => BuildProject;
            set => BuildProject = value as StationBuildProject;
        }

        public StationBuildProject BuildProject
        {
            get => _buildProject;
            set => _buildProject = value;
        }

        public override Percentage? PercentComplete
        {
            get
            {
                if (BuildProject != null)
                {
                    return BuildProject.PercentComplete;
                }

                return null;
            }
        }

        public override bool IsCancelledOnRouteChange => true;

        public override bool IsRouteCancelledOnAssign => true;

        public override bool IsCancelledOnMove => true;

        public override bool IsComplete => (BuildProject != null) && BuildProject.IsCompleted;

        public override FleetOrder Create()
        {
            return new BuildStationOrder();
        }

        public override IEnumerable<object> FindTargets([NotNull] Fleet source)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            List<StationDesign> designs = new List<StationDesign>();
            List<object> targets = new List<object>();
            CivilizationManager _civM = GameContext.Current.CivilizationManagers[source.Owner];

            if (_civM == null)
            {
                GameLog.Core.General.WarnFormat(
                    "Failed to load CivilizationManager for fleet owner (fleet ID = {0}, owner ID = {1})",
                    source.ObjectID,
                    (source.Owner != null) ? source.Owner.ShortName : source.OwnerID.ToString());
                return targets;
            }

            foreach (StationDesign stationDesign in _civM.TechTree.StationDesigns)
            {
                if (TechTreeHelper.MeetsTechLevels(_civM, stationDesign))
                {
                    designs.Add(stationDesign);
                }
            }

            for (int i = 0; i < designs.Count; i++)
            {
                for (int j = 0; j < designs.Count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    foreach (TechObjectDesign obsoleteDesign in designs[i].ObsoletedDesigns)
                    {
                        if (obsoleteDesign != designs[j])
                        {
                            continue;
                        }

                        designs.RemoveAt(j);
                        if (i > j)
                        {
                            i--;
                        }

                        j--;
                    }
                }
            }

            foreach (StationDesign design in designs)
            {
                targets.Add(new StationBuildProject(new FleetProductionCenter(source), design));
                //GameLog.Core.Stations.DebugFormat("{0} {1} at {2} is building a {3}", source.ObjectID, source.Name, source.Location, design);
            }

            return targets;
        }

        public override bool IsValidOrder(Fleet fleet)
        {
            if (fleet.Sector.Station != null)
            {
                return true;
            }

            if (fleet.Sector.IsOwned && (fleet.Sector.Owner != fleet.Owner))
            {
                return false;
            }

            foreach (Ship ship in fleet.Ships)
            {
                if (ship.ShipType == ShipType.Construction)
                {
                    return true;
                }

            }
            return false;
        }

        public override bool CanAssignOrder(Fleet fleet)
        {
            if (!IsValidOrder(fleet))
            {
                return false;
            }

            // if build order already set, can't assign it again
            if (fleet.Order is BuildStationOrder)
            {
                if (fleet.Order.PercentComplete != null)
                {
                    if (fleet.Order.PercentComplete * 100 < 1)
                    {
                        return false;
                    }
                }

            }

            // can't start building if any other ship is already building an outpost
            foreach (Fleet otherFleet in GameContext.Current.Universe.FindAt<Fleet>(fleet.Location))
            {
                if ((otherFleet != fleet) && (otherFleet.Order is BuildStationOrder))
                {
                    return false;
                }
            }

            // needs to be a construction ship
            foreach (Ship ship in fleet.Ships)
            {
                if (ship.ShipType == ShipType.Construction)
                {
                    return true;
                }
            }

            return false;
        }

        public override bool IsTargetRequired(Fleet fleet)
        {
            return true;
        }

        protected internal override void OnTurnBeginning()  // here Station actually are build
        {
            base.OnTurnBeginning();

            if (!IsAssigned)
            {
                return;
            }

            StationBuildProject project = _buildProject;
            string _text;

            if (project != null)
            {
                _text = "Step_8380:; Turn " + GameContext.Current.TurnNumber + ": "
                    + project.Location + "> project: Builder = " + project.Builder + ", BuildDesign = " + project.BuildDesign;
                Console.WriteLine(_text);
                //GameLog.Core.Stations.DebugFormat("project: Builder = {2}, BuildDesign = {1}, Description = {0} ", project.Description, project.BuildDesign, project.Builder);
            }

            if ((project == null) || (project.ProductionCenter == null) || project.IsCompleted)
            {
                return;
            }

            CivilizationManager _civM = GameContext.Current.CivilizationManagers[project.Builder];
            if (_civM == null)
            {
                Civilization owner = project.ProductionCenter.Owner;
                GameLog.Core.General.WarnFormat(
                    "Failed to load CivilizationManager for build project owner (build project ID = {0}, owner ID = {1})",
                    project.ProductionCenter.ObjectID,
                    (owner != null) ? owner.ShortName : "null");
                return;
            }

            if (_civM.Civilization.IsHuman)
            {
                //Debugger.Break();
            }

            int buildOutput = project.ProductionCenter.GetBuildOutput(0);

            int _used_Duranium_2 = 1 + _civM.Resources[ResourceType.Duranium].CurrentValue / 10;
            int _used_Duranium_1 = 1 + _civM.AverageTechLevel * 10; // 2026-05-13

            int _used_Duranium = (_used_Duranium_1 > _used_Duranium_2) ? _used_Duranium_2 : _used_Duranium_1;

            ResourceValueCollection resources = new ResourceValueCollection
            {
                [ResourceType.Duranium] = _used_Duranium
            };

            ResourceValueCollection usedResources = resources.Clone();

            project.Advance(ref buildOutput, usedResources);

            //DuraniumBefore = usedResources[ResourceType.Duranium] - resources[ResourceType.Duranium];

            _text = "Step_8390:; " + project.Location
                + " > project: Builder = " + project.Builder
                + ", BuildDesign = " + project.BuildDesign
                + ", Duranium before = " + _civM.Resources[ResourceType.Duranium].CurrentValue
                + ", AdjustValue = " + _used_Duranium
                ;
            Console.WriteLine(_text);
            //GameLog.Core.Production.DebugFormat("project: Builder = {0}, BuildDesign = {1}, Duranium before {2}, AdjustValue = {3}", project.Builder
            //    , project.BuildDesign, _civM.Resources[ResourceType.Duranium].CurrentValue
            //    , usedResources[ResourceType.Duranium] - resources[ResourceType.Duranium]);

            _ = _civM.Resources[ResourceType.Duranium].AdjustCurrent(
                //usedResources[ResourceType.Duranium] - resources[ResourceType.Duranium]);
                _used_Duranium * -1);

            _civM.Duranium_Consume += _used_Duranium;

            _text = GameEngine.LocationString(project.Location.ToString())
                + " > ...building a station .. used Duranium = " + _used_Duranium

                ;
            Console.WriteLine("Step_5476:; > " + _text);

            _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, project.Location, _text, _text, "", SitRepPriority.GrayDark));
        }

        protected internal override void OnOrderCompleted()
        {
            base.OnOrderCompleted();

            if (!_finished && (BuildProject != null))
            {
                BuildProject.Finish();
                _finished = true;
            }
           ;
            Ship destroyedShip = Fleet.Ships.FirstOrDefault(o => o.ShipType == ShipType.Construction);
            if (destroyedShip != null)
            {
                _ = GameContext.Current.Universe.Destroy(destroyedShip);
            }

            //        _text = "Step_8395: " + project.Location
            //+ " > project: Builder = " + project.Builder
            //+ ", BuildDesign = " + project.BuildDesign
            //+ ", Duranium before = " + _civM.Resources[ResourceType.Duranium].CurrentValue
            ////+ ", AdjustValue = " + usedResources[ResourceType.Duranium] - resources[ResourceType.Duranium]
            //;
            //Console.WriteLine(_text);
            GameLog.Core.Stations.DebugFormat("Destroyed = {0}", destroyedShip);
        }

        public override void OnFleetMoved()
        {
            base.OnFleetMoved();
            BuildProject?.Cancel();
        }

        #region FleetProductionCenter Class

        internal class FleetProductionCenter : IProductionCenter
        {
            private readonly int _fleetId;
            private readonly BuildSlot _buildSlot;


            public FleetProductionCenter(Fleet fleet)
            {
                if (fleet == null)
                {
                    throw new ArgumentNullException("fleet");
                }

                _fleetId = fleet.ObjectID;
                _buildSlot = new BuildSlot();
            }



            public Fleet Fleet => GameContext.Current.Universe.Objects[_fleetId] as Fleet;

            #region IProductionCenter Members

            public IIndexedEnumerable<BuildSlot> BuildSlots => IndexedEnumerable.Single(_buildSlot);

            public int GetBuildOutput(int slot)
            {
                return Fleet.Ships.Where(o => o.ShipType == ShipType.Construction).Sum(o => o.ShipDesign.WorkCapacity);
            }

            public IList<BuildQueueItem> BuildQueue => new ReadOnlyCollection<BuildQueueItem>(new List<BuildQueueItem>());

            public void ProcessQueue() { }

            #endregion

            #region IUniverseObject Members

            public int ObjectID => Fleet.ObjectID;

            public MapLocation Location => Fleet.Location;

            public int OwnerID => Fleet.OwnerID;

            public Civilization Owner => Fleet.Owner;

            #endregion
        }

        #endregion
    }

    #endregion

    #region Explore Order

    [Serializable]
    public sealed class ExploreOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_EXPLORE");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_STATUS_EXPLORE");
        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_STATUS_EXPLORE"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;

        public override bool IsCancelledOnRouteChange => true;

        public override FleetOrder Create()
        {
            return new ExploreOrder();
        }

        protected internal override void OnTurnBeginning()
        {
            base.OnTurnBeginning();
            if (!IsAssigned)
            {
                return;
            }
            if (Fleet == null)
            {
                return;
            }
            string _text;
            string _fleetText;

            _text = "Step_5552:; " + UnitAI.CreateUpdateFleetText(Fleet, out _fleetText);
            //Console.WriteLine(_text);

            // checkScoutShips;  
            // Minor's ships are defined as Scout with the intention to fly around like Scouts
            //Debugger.Break();
            if (Fleet.Owner.IsHuman)
            {
                //Debugger.Break(); 
            }

            //StarSystem fleetSystem = GameContext.Current.CivilizationManagers[Fleet.OwnerID].HomeSystem;
            //StarSystem homeSystem = GameContext.Current.CivilizationManagers[Fleet.OwnerID].HomeSystem;
            //StarSystem bestSystem;

            //if (UnitAI.GetBestSystemFor_Science(Fleet, out bestSystem))
            //{
            //    if (bestSystem.Location != fleetSystem.Location)
            //    {
            //        Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { bestSystem.Sector }));
            //        Fleet.AITypeUnit = UnitAIType.Explorer;
            //        Fleet.Activity = UnitActivity.Mission;
            //    }
            //}

            //    //this crashes on OnTurnBeginning

            //    //if (!Fleet.Route.IsEmpty && Fleet.Route.Waypoints.LastOrDefault().X == homeSystem.Location.X)
            //    //{
            //    //    if (UnitAI.GetBestSectorTo_Explore(Fleet, out Sector bestSector))
            //    //    {
            //    //        Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { bestSector }));
            //    //        Fleet.AITypeUnit = UnitAIType.Explorer;
            //    //        Fleet.Activity = UnitActivity.Mission;
            //    //    }
            //    //}

            //    if (Fleet.Route.IsEmpty && (Fleet.AITypeUnit != UnitAIType.SystemAttack || Fleet.AITypeUnit != UnitAIType.Reserve))
            //{
            //    if (UnitAI.GetBestSectorTo_Explore(Fleet, out Sector bestSector))
            //    {
            //        Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { bestSector }));
            //        Fleet.AITypeUnit = UnitAIType.Explorer;
            //        Fleet.Activity = UnitActivity.Mission;
            //    }
            //    else
            //    {
            //        //StarSystem homeSystem = GameContext.Current.CivilizationManagers[Fleet.OwnerID].HomeSystem;                    
            //        //StarSystem fleetSystem = GameContext.Current.CivilizationManagers[Fleet.OwnerID].HomeSystem;  


            //        // fly somewhere
            //        if (Fleet.Sector.System != null)
            //        {
            //            fleetSystem = Fleet.Sector.System;
            //        }

            //        if (UnitAI.GetBestSystemFor_Science(Fleet, out bestSystem))
            //        {
            //            if (bestSystem.Location != fleetSystem.Location)
            //            {
            //                //Sector _bestSystemSector = new Sector();
            //                Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { bestSystem.Sector }));
            //                Fleet.AITypeUnit = UnitAIType.Explorer;
            //                Fleet.Activity = UnitActivity.Mission;
            //            }
            //            else
            //            {
            //                // 'vacation at home' 
            //                Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { homeSystem.Sector }));
            //                Fleet.AITypeUnit = UnitAIType.Explorer;
            //                Fleet.Activity = UnitActivity.Mission;
            //            }
            //        }
            //    }
            //}
            //_text = "Step_5554:; " + UnitAI.CreateUpdateFleetText(Fleet, out _fleetText);
            //Console.WriteLine(_text);
        }
    }

    #endregion ExploreOrder

    #region TravelOrder

    [Serializable]
    public sealed class TravelOrder : FleetOrder
    {
        public override string OrderName => ResourceManager.GetString("FLEET_ORDER_TRAVEL");

        public override string Status => ResourceManager.GetString("FLEET_ORDER_STATUS_TRAVEL");

        //public override string TaskForceStatusText => string.Format(ResourceManager.GetString("FLEET_ORDER_STATUS_TRAVEL"), Status);
        public new string TaskForceStatusText => GetTaskForceStatusText();
        public override bool WillEngageHostiles => false;

        public override bool IsCancelledOnRouteChange => true;

        public override FleetOrder Create()
        {
            return new TravelOrder();
        }

        protected internal override void OnTurnBeginning()
        {
            GameEngine.DummyCodeComment("TravelOrder");

            base.OnTurnBeginning();
            if (!IsAssigned)
            {
                return;
            }
            if (Fleet == null)
            {
                return;
            }

            //if (Fleet.Route.IsEmpty && (Fleet.AITypeUnit != AITypeUnit.SystemAttack || Fleet.AITypeUnit != AITypeUnit.Reserve))
            //{
            //    Fleet.Order = FleetOrders_All.IdleOrder;
            //    //if (UnitAI.GetBestSectorTo_Explore(Fleet, out Sector bestSector))
            //    //{
            //    //    Fleet.SetRouteInternal(AStar.FindPath(Fleet, PathOptions.SafeTerritory, null, new List<Sector> { bestSector }));
            //    //    Fleet.AITypeUnit = AITypeUnit.Explorer;
            //    //    Fleet.Activity = UnitActivity.Mission;
            //    //}
            //}
        }
    }

    #endregion
}
