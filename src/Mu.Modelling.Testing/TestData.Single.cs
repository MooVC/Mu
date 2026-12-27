namespace Mu.Modelling.Testing
{
    using System.Diagnostics.CodeAnalysis;
    using MooVC.Syntax.CSharp;

    /// <summary>
    /// Provides sample models and their graph nodes for tests.
    /// </summary>
    public static partial class TestData
    {
        /// <summary>
        /// Exposes the graph of a mechanics shop with a single car unit.
        /// </summary>
        [SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "The name is appropriate in this context.")]
        public static partial class Single
        {
            /// <summary>
            /// The areas in the sample model.
            /// </summary>
            public static readonly Model.Graph.Areas Areas;

            /// <summary>
            /// The area that represents the mechanics shop.
            /// </summary>
            public static readonly Model.Graph.Areas.Area Mechanics;

            /// <summary>
            /// The units managed by the mechanics shop.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units Units;

            /// <summary>
            /// The unit that models a car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit Car;

            /// <summary>
            /// The components defined by the car unit.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Components Components;

            /// <summary>
            /// The component representing tyre pressure.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Components.Component Pressure;

            /// <summary>
            /// The wheel component of the car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Components.Component Wheel;

            /// <summary>
            /// The identity definition for the car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Identity Identity;

            /// <summary>
            /// The registration component that identifies a car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Identity.Component Registration;

            /// <summary>
            /// The lists defined by the car unit.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Lists Lists;

            /// <summary>
            /// The list of wheel positions on a car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Lists.List Location;

            /// <summary>
            /// The operations supported by the car unit.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Features Features;

            /// <summary>
            /// The query that finds cars by make or model.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Features.Feature FindCarsBy;

            /// <summary>
            /// The operation that registers a car.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Features.Feature Register;

            /// <summary>
            /// The operation that removes a car from the register.
            /// </summary>
            public static readonly Model.Graph.Areas.Area.Units.Unit.Features.Feature Unregister;

            /// <summary>
            /// The model from which the sample graph nodes are constructed.
            /// </summary>
            public static readonly Model Model;

            [SuppressMessage("Minor Code Smell", "S3963:\"static\" fields should be initialized inline", Justification = "Order of initialization is required.")]
            static Single()
            {
                Model = new Model()
                    .Defines(mechanics => mechanics
                        .DescribedAs("Represents a Mechanics Shop")
                        .Named("Mechanics")
                        .ResponsibleFor(car => car
                            .AttributedWith((Name: "Doors", Type: typeof(byte)), doors => doors.DescribedAs("The Number of Passenger Doors"))
                            .AttributedWith((Name: "Make", Type: typeof(string)), make => make.DescribedAs("The Manufacturer of the Car"))
                            .AttributedWith((Name: "Model", Type: typeof(string)), model => model.DescribedAs("The Manufacturer Ascribed Name"))
                            .AttributedWith(model => model
                                .DescribedAs("The Wheels Attached to the Car")
                                .Named("Wheels")
                                .OfType(type => type
                                    .IsArray(true)
                                    .Named((Name: "Wheel", Qualifier: "MooVC.Testing.Mechanics.Car"))))
                            .DescribedAs("Represents a Vehicle that has utilizes the services of the Mechanics")
                            .Featuring(DefineFindCarsBy)
                            .Featuring(DefineRegister)
                            .Featuring(DefineUnregister)
                            .IdentifiedBy(identity => DefineRegistration(identity.Component))
                            .Named("Car")
                            .Owns(DefinePressure)
                            .Owns(DefineWheel)
                            .Sets(DefineLocations)))
                    .DescribedAs("Test Model")
                    .For("MooVC")
                    .Named("Testing");

                Areas = new Model.Graph.Areas(Model, Model.Areas);
                Mechanics = new Model.Graph.Areas.Area(Areas, 0, Model, Model.Areas[0]);
                Units = new Model.Graph.Areas.Area.Units(Mechanics, Model, Mechanics._Value.Units);
                Car = new Model.Graph.Areas.Area.Units.Unit(Units, 0, Model, Units._Value[0]);
                Components = new Model.Graph.Areas.Area.Units.Unit.Components(Car, Model, Car._Value.Components);
                Pressure = new Model.Graph.Areas.Area.Units.Unit.Components.Component(Components, 0, Model, Components._Value[0]);
                Wheel = new Model.Graph.Areas.Area.Units.Unit.Components.Component(Components, 1, Model, Components._Value[1]);
                Identity = new Model.Graph.Areas.Area.Units.Unit.Identity(Car, Model, Car._Value.Identity);
                Registration = new Model.Graph.Areas.Area.Units.Unit.Identity.Component(Identity, Model, Identity._Value.Component);
                Lists = new Model.Graph.Areas.Area.Units.Unit.Lists(Car, Model, Car._Value.Lists);
                Location = new Model.Graph.Areas.Area.Units.Unit.Lists.List(Lists, 0, Model, Lists._Value[0]);
                Features = new Model.Graph.Areas.Area.Units.Unit.Features(Car, Model, Car._Value.Features);
                FindCarsBy = new Model.Graph.Areas.Area.Units.Unit.Features.Feature(Features, 0, Model, Features._Value[0]);
                Register = new Model.Graph.Areas.Area.Units.Unit.Features.Feature(Features, 1, Model, Features._Value[1]);
                Unregister = new Model.Graph.Areas.Area.Units.Unit.Features.Feature(Features, 2, Model, Features._Value[2]);
            }

            private static Feature DefineFindCarsBy(Feature findCarsBy)
            {
                return findCarsBy
                    .DescribedAs("Finds Cars By Make and/or Model")
                    .IsNonMutational()
                    .Named("FindCarsBy")
                    .Returning(cars => cars
                        .Named("Cars")
                        .OfType((Name: "Car", Qualifier: "MooVC.Testing.Mechanics.Car"), type => type.IsArray(true)))
                    .Using(make => make
                        .DefaultedTo("default")
                        .Named("Make")
                        .OfType(typeof(string), type => type.IsNullable(true)))
                    .Using(model => model
                        .DefaultedTo("default")
                        .Named("Model")
                        .OfType(typeof(string), type => type.IsNullable(true)));
            }

            private static List DefineLocations(List locations)
            {
                return locations
                    .Containing((Description: "The Front Left Wheel", Name: "FrontLeft"))
                    .Containing((Description: "The Front Right Wheel", Name: "FrontRight"))
                    .Containing((Description: "The Rear Left Wheel", Name: "RearLeft"))
                    .Containing((Description: "The Rear Right Wheel", Name: "RearRight"))
                    .DescribedAs("Represents the Location of the Wheel on the Car")
                    .Named("Locations");
            }

            private static Component DefinePressure(Component pressure)
            {
                return pressure
                    .AttributedWith(unit => unit
                        .DescribedAs("The Unit of Measurement Associated with the Pressure")
                        .Named("Unit")
                        .OfType((Name: "Unit", Qualifier: "MooVC.Testing.Mechanics.Car")))
                    .AttributedWith(value => value
                        .DescribedAs("The Value Associated with the Pressure based on the Unit")
                        .Named("Value")
                        .OfType(typeof(decimal)))
                    .DescribedAs("Represents a Pressure Measurement Associated with a Wheel")
                    .Named("Pressure");
            }

            private static Feature DefineRegister(Feature register)
            {
                return register
                    .DescribedAs("Registers a Car within the Mechanics System")
                    .IsMutational(mutational => mutational
                        .IsCreational()
                        .Raises("Registered"))
                    .Named("Register")
                    .Using((Name: "Doors", Type: typeof(byte)))
                    .Using((Name: "Make", Type: typeof(string)))
                    .Using((Name: "Model", Type: typeof(string)));
            }

            private static Component DefineRegistration(Component registration)
            {
                return registration
                    .AttributedWith(number => number
                        .DescribedAs("The unique number attributed to the Car")
                        .Named("Number")
                        .OfType((Name: "string", Qualifier: "System")))
                    .DescribedAs("Represents a Registration for a Car")
                    .Named("Registration");
            }

            private static Feature DefineUnregister(Feature unregister)
            {
                return unregister
                    .DescribedAs("Removes a Car from the Mechanics System")
                    .IsMutational(mutational => mutational
                        .IsTransitional()
                        .Raises("Unregistered"))
                    .Named("Unregister");
            }

            private static Component DefineWheel(Component wheel)
            {
                return wheel
                    .DescribedAs("Represents a Wheel Attached to the Car")
                    .AttributedWith(pressure => pressure
                        .DescribedAs("The Pressure of the Tyre on the Wheel")
                        .Named("Pressure")
                        .OfType((Name: "Pressure", Qualifier: "MooVC.Testing.Mechanics.Car")))
                    .IdentifiedBy(location => location
                        .DescribedAs("The Location of the Wheel on the Car")
                        .Named("Location")
                        .OfType((Name: "Locations", Qualifier: "MooVC.Testing.Mechanics.Car")))
                    .Named("Wheel");
            }
        }
    }
}