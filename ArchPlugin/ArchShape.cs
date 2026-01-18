using ArchPlugin.Model;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Colors;
using System;

namespace ArchPlugin
{
    public class ArchShape
    {
        [CommandMethod("ARCHPROFILE")]
        public void OpenArchUI()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            ArchInputWindow win = new ArchInputWindow(doc);
            Application.ShowModalWindow(win);
        }

        // main method
        public static void DrawArchProfile(Document doc, ArchParameters p)
        {
            Database db = doc.Database;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt =
                    (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

                BlockTableRecord btr =
                    (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace],
                        OpenMode.ForWrite);
                //layers
                EnsureLayer(tr, db, "solid", "Continuous", 1);
                EnsureLayer(tr, db, "double dash", "DASHED2", 3, 10);
                EnsureLayer(tr, db, "single dash", "DASHED", 4, 10);

                ObjectId dimStyleId = EnsureIsoDimStyle(tr, db);

                double half = p.BaseLength / 2.0;

                //baseline
                Line baseLine = new Line(
                    new Point3d(-half, 0, 0),
                    new Point3d(half, 0, 0));
                baseLine.Layer = "solid";
                Add(tr, btr, baseLine);

                //siderise
                Line leftRise = new Line(
                    new Point3d(-half, 0, 0),
                    new Point3d(-half, p.SideRise, 0));
                leftRise.Layer = "solid";

                Line rightRise = new Line(
                    new Point3d(half, 0, 0),
                    new Point3d(half, p.SideRise, 0));
                rightRise.Layer = "solid";

                Add(tr, btr, leftRise);
                Add(tr, btr, rightRise);

                //arch
                double a = half;
                double b = p.ArchRise - p.SideRise;   

                Ellipse arch = new Ellipse(
                    new Point3d(0, p.SideRise, 0),    
                    Vector3d.ZAxis,
                    new Vector3d(a, 0, 0),
                    b / a,
                    0,
                    Math.PI);
                arch.Layer = "solid";
                Add(tr, btr, arch);

               //centre line
                Line centerLine = new Line(
                    new Point3d(0, 0, 0),
                    new Point3d(0, p.ArchRise, 0));
                centerLine.Layer = "single dash";
                Add(tr, btr, centerLine);

                //offset
                Curve offLeft = OffsetOutside(tr, btr, leftRise, p.Thickness);
                Curve offRight = OffsetOutside(tr, btr, rightRise, p.Thickness);
                Curve offArch = OffsetOutside(tr, btr, arch, p.Thickness);

               //connector line
                Line leftConnector = new Line(
                    leftRise.StartPoint,
                    offLeft.StartPoint);
                leftConnector.Layer = "solid";

                Line rightConnector = new Line(
                    rightRise.StartPoint,
                    offRight.StartPoint);
                rightConnector.Layer = "solid";

                Add(tr, btr, leftConnector);
                Add(tr, btr, rightConnector);

                //top horizontal line
                Line topOffset = new Line(
                    offLeft.EndPoint,
                    offRight.EndPoint);
                topOffset.Layer = "double dash";
                Add(tr, btr, topOffset);

                //dimensions
                AddDimensions(tr, btr, dimStyleId, p, half);

                tr.Commit();
            }
        }

        
        private static void Add(Transaction tr, BlockTableRecord btr, Entity e)
        {
            btr.AppendEntity(e);
            tr.AddNewlyCreatedDBObject(e, true);
        }

        private static Curve OffsetOutside(
            Transaction tr,
            BlockTableRecord btr,
            Curve c,
            double d)
        {
            DBObjectCollection p1 = c.GetOffsetCurves(d);
            DBObjectCollection p2 = c.GetOffsetCurves(-d);

            Curve c1 = (Curve)p1[0];
            Curve c2 = (Curve)p2[0];

            Curve outside =
                c1.GeometricExtents.MaxPoint.DistanceTo(Point3d.Origin) >
                c2.GeometricExtents.MaxPoint.DistanceTo(Point3d.Origin)
                ? c1 : c2;

            outside.Layer = "solid";
            Add(tr, btr, outside);
            return outside;
        }

        private static void EnsureLayer(
            Transaction tr,
            Database db,
            string name,
            string linetype,
            short color,
            double scale = 1)
        {
            LayerTable lt =
                (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

            if (!lt.Has(name))
            {
                lt.UpgradeOpen();
                LinetypeTable ltt =
                    (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);

                if (!ltt.Has(linetype))
                    db.LoadLineTypeFile(linetype, "acad.lin");

                LayerTableRecord ltr = new LayerTableRecord
                {
                    Name = name,
                    Color = Color.FromColorIndex(ColorMethod.ByAci, color),
                    LinetypeObjectId = ltt[linetype]
                };

                lt.Add(ltr);
                tr.AddNewlyCreatedDBObject(ltr, true);
            }
        }

        private static ObjectId EnsureIsoDimStyle(Transaction tr, Database db)
        {
            DimStyleTable dst =
                (DimStyleTable)tr.GetObject(db.DimStyleTableId, OpenMode.ForRead);

            if (!dst.Has("ARCH_ISO"))
            {
                dst.UpgradeOpen();
                DimStyleTableRecord d = new DimStyleTableRecord
                {
                    Name = "ARCH_ISO",
                    Dimtxt = 25,
                    Dimasz = 25,
                    Dimclrt = Color.FromColorIndex(ColorMethod.ByAci, 3),
                    Dimclrd = Color.FromColorIndex(ColorMethod.ByAci, 7),
                    Dimclre = Color.FromColorIndex(ColorMethod.ByAci, 7)
                };
                dst.Add(d);
                tr.AddNewlyCreatedDBObject(d, true);
            }
            return dst["ARCH_ISO"];
        }

        private static void AddDimensions(
            Transaction tr,
            BlockTableRecord btr,
            ObjectId style,
            ArchParameters p,
            double half)
        {
            AddDim(tr, btr,
                new Point3d(-half, 0, 0),
                new Point3d(half, 0, 0),
                new Point3d(0, -80, 0), style);

            AddDim(tr, btr,
                new Point3d(-half, 0, 0),
                new Point3d(-half, p.SideRise, 0),
                new Point3d(-half - 80, p.SideRise / 2, 0), style);

            AddDim(tr, btr,
                new Point3d(0, 0, 0),
                new Point3d(0, p.ArchRise, 0),
                new Point3d(80, p.ArchRise / 2, 0), style);

            AddDim(tr, btr,
                new Point3d(half, p.SideRise, 0),
                new Point3d(half + p.Thickness, p.SideRise, 0),
                new Point3d(half + p.Thickness / 2, p.SideRise + 60, 0), style);
        }

        private static void AddDim(
            Transaction tr,
            BlockTableRecord btr,
            Point3d p1,
            Point3d p2,
            Point3d loc,
            ObjectId style)
        {
            AlignedDimension d = new AlignedDimension(p1, p2, loc, "", style);
            btr.AppendEntity(d);
            tr.AddNewlyCreatedDBObject(d, true);
        }
    }
}
